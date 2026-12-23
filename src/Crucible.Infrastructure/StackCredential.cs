using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using Meziantou.Framework.Win32;

namespace Crucible.Infrastructure;

internal static partial class StackCredential
{
    public static async Task<(string Key, string Value)> ResolveAsync(LocalStackPaths paths, string workspace,
        string? passphraseFile, bool create, CancellationToken cancellationToken)
    {
        if (passphraseFile is not null)
        {
            if (!Path.IsPathFullyQualified(passphraseFile))
            {
                throw new LocalStackException("The headless passphrase file must have an absolute path.");
            }

            var full = Path.GetFullPath(passphraseFile);
            var directory = LocalStackPaths.Resolve(Path.GetDirectoryName(full)!, true);
            var file = Path.Combine(directory, Path.GetFileName(full));
            if (LocalStackPaths.IsWithin(file, workspace) || LocalStackPaths.IsWithin(file, paths.State))
            {
                throw new LocalStackException("Keep the passphrase file outside the workspace and state directories.");
            }

            LocalStackPaths.RequireOrdinaryFile(file);
            if (OperatingSystem.IsWindows())
            {
                VerifyWindowsProtection(file);
            }
            else if ((File.GetUnixFileMode(file) & ~(UnixFileMode.UserRead | UnixFileMode.UserWrite)) != 0)
            {
                throw new LocalStackException("Restrict the passphrase file to owner-only read and write.");
            }

            var secret = await File.ReadAllTextAsync(file, cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(secret) || secret.Length > 4096)
            {
                throw new LocalStackException("The passphrase file must contain a nonempty passphrase.");
            }

            return ("PULUMI_CONFIG_PASSPHRASE_FILE", file);
        }

        var application = "Crucible/" + paths.Name;
        string? secretValue;
        try
        {
            if (OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600))
            {
                var credential = CredentialManager.ReadCredential(application);
                secretValue = credential?.Password;
                if (secretValue is null && create)
                {
                    secretValue = NewSecret();
                    CredentialManager.WriteCredential(application, "crucible", secretValue, CredentialPersistence.LocalMachine);
                }
            }
            else if (OperatingSystem.IsMacOS())
            {
                secretValue = MacKeychain.Read(application);
                if (secretValue is null && create)
                {
                    secretValue = NewSecret();
                    MacKeychain.Add(application, secretValue);
                }
            }
            else
            {
                var result = await LocalTool.RunAsync("secret-tool", ["lookup", "crucible-stack", paths.Name],
                    cancellationToken).ConfigureAwait(false);
                if (result.ExitCode == 0)
                {
                    secretValue = result.Output.TrimEnd('\r', '\n');
                }
                else if (result.ExitCode == 1 && create)
                {
                    secretValue = NewSecret();
                    await LocalTool.ReadAsync("secret-tool", ["store", "--label=Crucible stack", "crucible-stack", paths.Name],
                        cancellationToken, input: secretValue).ConfigureAwait(false);
                }
                else
                {
                    secretValue = null;
                }
            }
        }
        catch (Win32Exception)
        {
            throw CredentialUnavailable();
        }

        if (string.IsNullOrEmpty(secretValue))
        {
            throw CredentialUnavailable();
        }

        return ("PULUMI_CONFIG_PASSPHRASE", secretValue);
    }

    private static string NewSecret() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

    private static LocalStackException CredentialUnavailable() =>
        new("The native credential for this stack is unavailable. Check access to your platform credential store and restore the original entry for an existing stack.");

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static void VerifyWindowsProtection(string file)
    {
        using var current = WindowsIdentity.GetCurrent();
        LocalStackPaths.VerifyWindowsProtection(new FileInfo(file).GetAccessControl(), current.User, "passphrase file");
    }

    // The native Keychain API keeps the value out of process arguments and terminal output.
    private static partial class MacKeychain
    {
        private const string Security = "/System/Library/Frameworks/Security.framework/Security";
        private const int ItemNotFound = -25300;

        public static string? Read(string service)
        {
            var status = Find(0, service.Length, service, 8, "crucible", out var length, out var data, 0);
            if (status == ItemNotFound)
            {
                return null;
            }

            if (status != 0)
            {
                throw CredentialUnavailable();
            }

            try
            {
                return Marshal.PtrToStringUTF8(data, length);
            }
            finally
            {
                _ = Free(0, data);
            }
        }

        public static void Add(string service, string secret)
        {
            if (Add(0, service.Length, service, 8, "crucible", secret.Length, secret, 0) != 0)
            {
                throw CredentialUnavailable();
            }
        }

        [LibraryImport(Security, EntryPoint = "SecKeychainFindGenericPassword", StringMarshalling = StringMarshalling.Utf8)]
        private static partial int Find(nint keychain, int serviceLength, string service, int accountLength, string account,
            out int length, out nint data, nint item);

        [LibraryImport(Security, EntryPoint = "SecKeychainAddGenericPassword", StringMarshalling = StringMarshalling.Utf8)]
        private static partial int Add(nint keychain, int serviceLength, string service, int accountLength, string account,
            int length, string data, nint item);

        [LibraryImport(Security, EntryPoint = "SecKeychainItemFreeContent")]
        private static partial int Free(nint attributes, nint data);
    }
}
