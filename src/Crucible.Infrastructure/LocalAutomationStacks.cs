using System.Collections;
using System.Text.Json;
using Crucible.Core.Workspaces;
using Pulumi.Automation;
using Pulumi.Automation.Commands;
using Pulumi.Automation.Commands.Exceptions;

namespace Crucible.Infrastructure;

public static class LocalAutomationStacks
{
    internal const string Project = "crucible-local";
    private const string CliVersion = "3.282.0";
    private const string CheckKey = "crucible-local:credential-check";
    private const string CheckValue = "crucible";

    public static Task<LocalStackPreview> CreateAndPreviewAsync(string workspace, string service, string? passphraseFile = null,
        CancellationToken cancellationToken = default) => PreviewEmptyAsync(workspace, service, passphraseFile, OpenMode.Create, cancellationToken);

    public static Task<LocalStackPreview> ReopenAndPreviewAsync(string workspace, string service, string? passphraseFile = null,
        CancellationToken cancellationToken = default) => PreviewEmptyAsync(workspace, service, passphraseFile, OpenMode.Reopen, cancellationToken);

    internal static Task<TResult> WithDeploymentStackAsync<TResult>(string workspace, string service, string? passphraseFile,
        Func<WorkspaceStack, LocalStackPaths, VerifiedDockerTarget, CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken) =>
        WithStackAsync(workspace, service, passphraseFile, OpenMode.CreateOrReopen, operation, cancellationToken);

    internal static Task<TResult> WithDestroyStackAsync<TResult>(string workspace, string service, string? passphraseFile,
        Func<WorkspaceStack, LocalStackPaths, VerifiedDockerTarget, CancellationToken, Task<TResult>> destroy,
        Func<LocalStackPaths, VerifiedDockerTarget, CancellationToken, Task<TResult>> whenAbsent, CancellationToken cancellationToken) =>
        WithStackAsync(workspace, service, passphraseFile, OpenMode.Destroy, destroy, cancellationToken, whenAbsent);

    private static Task<LocalStackPreview> PreviewEmptyAsync(string workspace, string service, string? passphraseFile,
        OpenMode mode, CancellationToken cancellationToken) =>
        WithStackAsync(workspace, service, passphraseFile, mode, async (stack, paths, docker, token) =>
        {
            await stack.PreviewAsync(new PreviewOptions { Program = PulumiFn.Create(static () => { }) }, token).ConfigureAwait(false);
            return new LocalStackPreview(paths.Name, paths.Backend, docker.Engine, CliVersion);
        }, cancellationToken);

    private static async Task<TResult> WithStackAsync<TResult>(string workspace, string service, string? passphraseFile, OpenMode mode,
        Func<WorkspaceStack, LocalStackPaths, VerifiedDockerTarget, CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken, Func<LocalStackPaths, VerifiedDockerTarget, CancellationToken, Task<TResult>>? whenAbsent = null)
    {
        string? initializingStack = null;
        try
        {
            var invocationDirectory = Directory.GetCurrentDirectory();
            var realWorkspace = LocalStackPaths.Resolve(Path.GetFullPath(workspace, invocationDirectory), true);
            var target = mode == OpenMode.Destroy
                ? ApiServiceResolver.ResolveIdentity(service, realWorkspace, invocationDirectory, cancellationToken)
                : ApiServiceResolver.Resolve(service, realWorkspace, invocationDirectory, cancellationToken).WorkspacePath;
            var paths = LocalStackPaths.For(target, service);
            RejectPulumiOverrides();

            if (LocalStackPaths.TryGetAttributes(paths.PulumiHome) is not null)
            {
                LocalStackPaths.RejectLinkedEntries(paths.PulumiHome, cancellationToken);
            }

            if (mode == OpenMode.Reopen && LocalStackPaths.TryGetAttributes(paths.Root) is null)
            {
                throw new LocalStackException("No existing stack was found for this canonical workspace and service.");
            }

            var docker = await LocalDockerTarget.ResolveAsync(cancellationToken).ConfigureAwait(false);

            if (whenAbsent is not null && LocalStackPaths.TryGetAttributes(paths.Root) is null)
            {
                var probe = Directory.CreateTempSubdirectory("crucible-docker-check-");
                try
                {
                    var engine = await LocalDockerTarget.VerifyDaemonAsync(docker.Context, docker.Endpoint, probe.FullName,
                        cancellationToken).ConfigureAwait(false);
                    var result = await whenAbsent(paths, new(docker.Context, docker.Endpoint, engine), cancellationToken).ConfigureAwait(false);
                    if (LocalStackPaths.TryGetAttributes(paths.Root) is null)
                    {
                        return result;
                    }
                }
                finally
                {
                    probe.Delete(recursive: true);
                }
            }

            LocalStackPaths.CreatePrivateDirectory(paths.State);
            LocalStackPaths.CreatePrivateDirectory(Path.GetDirectoryName(paths.Root)!);
            LocalStackPaths.CreatePrivateDirectory(paths.Root);
            var lockPath = Path.Combine(paths.Root, "operation.lock");
            if (LocalStackPaths.TryGetAttributes(lockPath) is not null)
            {
                LocalStackPaths.RequireOrdinaryFile(lockPath);
            }

            using var operationLock = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            LocalStackPaths.RejectLinkedEntries(paths.Root, cancellationToken);
            var metadata = Directory.EnumerateFileSystemEntries(paths.Root).Any(path => path != lockPath);
            var create = mode == OpenMode.Create || (mode == OpenMode.CreateOrReopen && !metadata);
            if (create && metadata)
            {
                throw new LocalStackException("This stack already has local metadata. Reopen it or investigate incomplete state.");
            }

            var engineId = await CheckDockerDaemonAsync(paths, docker.Context, docker.Endpoint, cancellationToken).ConfigureAwait(false);
            if (!metadata && whenAbsent is not null)
            {
                return await whenAbsent(paths, new(docker.Context, docker.Endpoint, engineId), cancellationToken).ConfigureAwait(false);
            }

            var verified = new VerifiedDockerTarget(docker.Context, docker.Endpoint, engineId);
            if (create && mode == OpenMode.CreateOrReopen)
            {
                await new LocalDeploymentDocker(verified, paths.Name, service).RequireAbsentAsync(null, cancellationToken).ConfigureAwait(false);
            }

            var cli = await CheckPulumiVersionAsync(cancellationToken).ConfigureAwait(false);
            (string Key, string Value)? explicitCredential = passphraseFile is null ? null
                : await StackCredential.ResolveAsync(paths, realWorkspace, passphraseFile, false, cancellationToken).ConfigureAwait(false);
            var enginePath = Path.Combine(paths.Root, "docker-engine");
            if (!create)
            {
                if (LocalStackPaths.TryGetAttributes(enginePath) is null)
                {
                    throw new LocalStackException($"Stack {paths.Name} has no recorded Docker engine. Investigate incomplete private state and the original credential before retrying.");
                }

                LocalStackPaths.RequireOrdinaryFile(enginePath);
                var recorded = await File.ReadAllTextAsync(enginePath, cancellationToken).ConfigureAwait(false);
                if (!engineId.Equals(recorded, StringComparison.Ordinal))
                {
                    throw new LocalStackException("The selected Docker engine differs from the engine recorded for this stack.");
                }

                LocalStackPaths.RequireOrdinaryFile(Path.Combine(paths.Settings, $"Pulumi.{paths.Name}.yaml"));
                LocalStackPaths.RequireOrdinaryFile(Path.Combine(paths.Settings, "Pulumi.yaml"));
                LocalStackPaths.RequireOrdinaryFile(paths.Checkpoint);
            }

            cancellationToken.ThrowIfCancellationRequested();
            initializingStack = create && mode == OpenMode.CreateOrReopen ? paths.Name : null;
            var passphrase = explicitCredential ?? await StackCredential.ResolveAsync(paths, realWorkspace, null, create,
                cancellationToken).ConfigureAwait(false);
            LocalStackPaths.CreatePrivateDirectory(paths.PulumiHome);
            LocalStackPaths.CreatePrivateDirectory(paths.Backend);
            LocalStackPaths.CreatePrivateDirectory(paths.Settings);
            var backendUri = new Uri(paths.Backend).AbsoluteUri;
            var options = new LocalWorkspaceOptions
            {
                WorkDir = paths.Settings,
                PulumiHome = paths.PulumiHome,
                PulumiCommand = cli,
                ProjectSettings = new ProjectSettings(Project, ProjectRuntimeName.Dotnet)
                {
                    Backend = new ProjectBackend { Url = backendUri }
                },
                SecretsProvider = "passphrase",
                EnvironmentVariables = new Dictionary<string, string?>
                {
                    ["PULUMI_BACKEND_URL"] = backendUri,
                    ["PULUMI_SKIP_UPDATE_CHECK"] = "true",
                    ["PULUMI_DISABLE_AUTOMATIC_PLUGIN_ACQUISITION"] = "true",
                    ["PULUMI_IGNORE_AMBIENT_PLUGINS"] = "true",
                    ["PULUMI_DISABLE_TELEMETRY"] = "true",
                    // The explicit provider host is the verified endpoint. Prevent a context override in the provider process.
                    ["DOCKER_CONTEXT"] = "",
                    [passphrase.Key] = passphrase.Value
                }
            };

            using var automation = await LocalWorkspace.CreateAsync(options, cancellationToken).ConfigureAwait(false);
            var stackName = $"organization/{Project}/{paths.Name}";
            if (create)
            {
                await automation.CreateStackAsync(stackName, cancellationToken).ConfigureAwait(false);
                await automation.SetConfigAsync(stackName, CheckKey, new ConfigValue(CheckValue, isSecret: true),
                    cancellationToken).ConfigureAwait(false);
            }

            var stack = await WorkspaceStack.SelectAsync(stackName, automation, cancellationToken).ConfigureAwait(false);
            var credential = await stack.GetConfigAsync(CheckKey, cancellationToken).ConfigureAwait(false);
            if (!credential.IsSecret || !credential.Value.Equals(CheckValue, StringComparison.Ordinal))
            {
                throw new LocalStackException("The stack's credential check could not be validated.");
            }

            if (create)
            {
                await File.WriteAllTextAsync(enginePath, engineId, cancellationToken).ConfigureAwait(false);
                initializingStack = null;
            }

            return await operation(stack, paths, verified, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (initializingStack is not null && (ex is OperationCanceledException || cancellationToken.IsCancellationRequested))
        {
            throw new WorkspaceException("CRU-CANCELLED", "local stack",
                $"initialization of {initializingStack} was cancelled and may have retained private state or a credential",
                "investigate this stack's private state and original credential before retrying.");
        }
        catch (CommandException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new LocalStackException("Pulumi could not open or operate on the local stack. Check the backend, stack metadata and original passphrase.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new LocalStackException("Local stack state, settings or credentials are inaccessible, unsupported, or already in use.");
        }
    }

    private static async Task<string> CheckDockerDaemonAsync(LocalStackPaths paths, string context, string endpoint,
        CancellationToken cancellationToken)
    {
        var tools = Path.Combine(paths.State, "tools");
        LocalStackPaths.RequireOrdinaryDirectoryIfPresent(tools);
        LocalStackPaths.CreatePrivateDirectory(tools);
        var check = Path.Combine(tools, Guid.NewGuid().ToString("N"));
        LocalStackPaths.CreatePrivateDirectory(check);
        try
        {
            return await LocalDockerTarget.VerifyDaemonAsync(context, endpoint, check, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            Directory.Delete(check, recursive: true);
        }
    }

    private enum OpenMode
    {
        Create,
        Reopen,
        CreateOrReopen,
        Destroy
    }

    private static void RejectPulumiOverrides()
    {
        foreach (DictionaryEntry variable in Environment.GetEnvironmentVariables())
        {
            var name = (string)variable.Key;
            if ((name.StartsWith("PULUMI_", StringComparison.OrdinalIgnoreCase) ||
                 name.StartsWith("OTEL_", StringComparison.OrdinalIgnoreCase)) &&
                name is not ("PULUMI_SKIP_UPDATE_CHECK" or "PULUMI_DISABLE_TELEMETRY"))
            {
                throw new LocalStackException("Conflicting ambient Pulumi or OpenTelemetry settings are present. Clear the overrides before opening local state.");
            }
        }
    }

    private static async Task<LocalPulumiCommand> CheckPulumiVersionAsync(CancellationToken cancellationToken)
    {
        try
        {
            var command = await LocalPulumiCommand.CreateAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
            if (command.Version?.ToString() == CliVersion)
            {
                return command;
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            throw new LocalStackException($"The required Pulumi CLI {CliVersion} is unavailable.");
        }

        throw new LocalStackException($"Pulumi CLI {CliVersion} is required for this local Automation integration.");
    }
}
