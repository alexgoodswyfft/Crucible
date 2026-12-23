using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace Crucible.Infrastructure;

internal sealed record LocalStackPaths(string Name, string State, string Root, string Backend, string Settings, string PulumiHome)
{
    public string Checkpoint => Path.Combine(this.Backend, ".pulumi", "stacks", LocalAutomationStacks.Project, this.Name + ".json");

    public static LocalStackPaths For(string workspace, string name)
    {
        var realWorkspace = Resolve(workspace, true);
        var state = Resolve(GetStateHome(), false);
        if (IsWithin(state, realWorkspace) || IsWithin(realWorkspace, state))
        {
            throw new LocalStackException("The resolved state directory is inside the workspace or contains it. Select a separate private per-user state location.");
        }

        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(realWorkspace + "\0" + name)));
        var stack = "svc-" + hash;
        var root = Path.Combine(state, "stacks", stack);
        var backend = Path.Combine(root, "backend");
        var settings = Path.Combine(root, "automation");
        var pulumiHome = Path.Combine(state, "pulumi");
        foreach (var path in new[] { root, backend, settings, pulumiHome })
        {
            RejectDirectoryAliases(state, path);
        }

        return new LocalStackPaths(stack, state, root, backend, settings, pulumiHome);
    }

    public static string Resolve(string path, bool mustExist)
    {
        if (!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\", StringComparison.Ordinal))
        {
            throw new LocalStackException("A required local directory does not have a supported absolute path.");
        }

        var fullPath = Path.GetFullPath(path);
        var root = Path.GetPathRoot(fullPath)!;
        var current = OperatingSystem.IsWindows() ? root.ToUpperInvariant() : root;
        foreach (var part in fullPath[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            var next = Path.Combine(current, part);
            var attributes = TryGetAttributes(next);
            if (attributes is null)
            {
                if (mustExist)
                {
                    throw new LocalStackException("A required local directory does not exist.");
                }

                current = next;
                continue;
            }

            var candidate = new DirectoryInfo(next);
            if (attributes.Value.HasFlag(FileAttributes.ReparsePoint))
            {
                var target = candidate.ResolveLinkTarget(returnFinalTarget: true);
                if (target is null || target.FullName.StartsWith(@"\\", StringComparison.Ordinal))
                {
                    throw new LocalStackException("A local directory alias has an unsupported target.");
                }

                current = Resolve(target.FullName, true);
            }
            else if (attributes.Value.HasFlag(FileAttributes.Directory))
            {
                current = ResolveExistingSpelling(current, part);
            }
            else
            {
                throw new LocalStackException("A required local directory is occupied by a file.");
            }
        }

        return Path.TrimEndingDirectorySeparator(current);
    }

    private static string ResolveExistingSpelling(string parent, string part)
    {
        // Enumerate literal names. In particular, '*' and '?' are ordinary Unix filename characters.
        var entries = Directory.EnumerateDirectories(parent).ToArray();
        var exact = Array.Find(entries, path => Path.GetFileName(path).Equals(part, StringComparison.Ordinal));
        if (exact is not null)
        {
            return exact;
        }

        if (OperatingSystem.IsWindows() || OperatingSystem.IsMacOS())
        {
            var normalized = OperatingSystem.IsMacOS() ? part.Normalize() : part;
            var aliases = entries.Where(path =>
            {
                var name = Path.GetFileName(path);
                return (OperatingSystem.IsMacOS() ? name.Normalize() : name).Equals(normalized, StringComparison.OrdinalIgnoreCase);
            }).Take(2).ToArray();
            if (aliases.Length == 1)
            {
                return aliases[0];
            }
        }

        throw new LocalStackException("A local directory does not have an unambiguous canonical spelling.");
    }

    public static bool IsWithin(string path, string parent)
    {
        return path.Equals(parent, StringComparison.Ordinal)
            || path.StartsWith(Path.EndsInDirectorySeparator(parent) ? parent : parent + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }

    public static FileAttributes? TryGetAttributes(string path)
    {
        try
        {
            return File.GetAttributes(path);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    public static void RejectLinkedEntries(string path, CancellationToken cancellationToken)
    {
        foreach (var entry in new DirectoryInfo(path).EnumerateFileSystemInfos())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var attributes = entry.Attributes;
            if (attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                throw new LocalStackException("A local stack metadata entry is linked. Verify the original state location.");
            }

            if (entry is DirectoryInfo)
            {
                RejectLinkedEntries(entry.FullName, cancellationToken);
            }
        }
    }
    public static void RequireOrdinaryDirectoryIfPresent(string path)
    {
        if (TryGetAttributes(path) is { } attributes &&
            (attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != FileAttributes.Directory)
        {
            throw new LocalStackException("A state directory has an unsupported file type or is linked.");
        }
    }

    public static void RequireOrdinaryFile(string path)
    {
        if (TryGetAttributes(path) is not { } attributes ||
            (attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
        {
            throw new LocalStackException("Required local state or credential file is missing or has an unsupported type.");
        }
    }

    public static void CreatePrivateDirectory(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            CreatePrivateWindowsDirectory(path);
        }
        else
        {
            const UnixFileMode mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
            Directory.CreateDirectory(path, mode);
            if ((File.GetUnixFileMode(path) & ~mode) != 0)
            {
                throw new LocalStackException("The per-user state directory must grant access only to its owner.");
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static void CreatePrivateWindowsDirectory(string path)
    {
        var directory = new DirectoryInfo(path);
        using var current = WindowsIdentity.GetCurrent();
        var user = current.User ?? throw new LocalStackException("The Windows user identity is unavailable.");
        if (!directory.Exists)
        {
            var protection = new DirectorySecurity();
            protection.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            var inheritance = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
            foreach (var principal in new[] { user, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                         new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null) })
            {
                protection.AddAccessRule(new FileSystemAccessRule(principal, FileSystemRights.FullControl,
                    inheritance, PropagationFlags.None, AccessControlType.Allow));
            }

            directory.Create(protection);
        }

        VerifyWindowsProtection(directory.GetAccessControl(), user, "state directory");
    }

    [SupportedOSPlatform("windows")]
    public static void VerifyWindowsProtection(FileSystemSecurity security, SecurityIdentifier? user, string description)
    {
        var rules = security.GetAccessRules(true, true, typeof(SecurityIdentifier));
        foreach (FileSystemAccessRule rule in rules)
        {
            var sid = (SecurityIdentifier)rule.IdentityReference;
            if (rule.AccessControlType == AccessControlType.Allow && sid != user &&
                !sid.IsWellKnown(WellKnownSidType.LocalSystemSid) && !sid.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid))
            {
                throw new LocalStackException($"Restrict the {description} to the current Windows user and system administrators.");
            }
        }
    }
    private static void RejectDirectoryAliases(string root, string path)
    {
        for (var next = path; !next.Equals(root, StringComparison.Ordinal); next = Path.GetDirectoryName(next)!)
        {
            var attributes = TryGetAttributes(next);
            if (attributes is not null &&
                (attributes.Value & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != FileAttributes.Directory)
            {
                throw new LocalStackException("A state directory has an unsupported file type or is linked.");
            }
        }
    }

    private static string GetStateHome()
    {
        if (OperatingSystem.IsWindows())
        {
            var localAppData = Environment.GetEnvironmentVariable("LOCALAPPDATA");
            return Path.Combine(string.IsNullOrEmpty(localAppData)
                ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) : localAppData, "Crucible");
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (OperatingSystem.IsMacOS())
        {
            return Path.Combine(home, "Library", "Application Support", "Crucible");
        }

        var configured = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        return Path.Combine(string.IsNullOrEmpty(configured) ? Path.Combine(home, ".local", "state") : configured, "crucible");
    }
}
