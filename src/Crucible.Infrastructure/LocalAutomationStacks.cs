using System.Collections;
using System.Text.Json;
using Crucible.Core.Workspaces;
using Pulumi.Automation;
using Pulumi.Automation.Commands;
using Pulumi.Automation.Commands.Exceptions;

namespace Crucible.Infrastructure;

public static class LocalAutomationStacks
{
    private const string Project = "crucible-local";
    private const string CliVersion = "3.282.0";
    private const string CheckKey = "crucible-local:credential-check";
    private const string CheckValue = "crucible";

    public static Task<LocalStackPreview> CreateAndPreviewAsync(string workspace, string service, string? passphraseFile = null,
        CancellationToken cancellationToken = default) => PreviewAsync(workspace, service, passphraseFile, true, cancellationToken);

    public static Task<LocalStackPreview> ReopenAndPreviewAsync(string workspace, string service, string? passphraseFile = null,
        CancellationToken cancellationToken = default) => PreviewAsync(workspace, service, passphraseFile, false, cancellationToken);

    private static async Task<LocalStackPreview> PreviewAsync(string workspace, string service, string? passphraseFile, bool create,
        CancellationToken cancellationToken)
    {
        try
        {
            var invocationDirectory = Directory.GetCurrentDirectory();
            var realWorkspace = LocalStackPaths.Resolve(Path.GetFullPath(workspace, invocationDirectory), true);
            var target = ApiServiceResolver.Resolve(service, realWorkspace, invocationDirectory, cancellationToken);
            var paths = LocalStackPaths.For(target.WorkspacePath, target.Name);
            RejectPulumiOverrides();

            if (LocalStackPaths.TryGetAttributes(paths.PulumiHome) is not null)
            {
                LocalStackPaths.RejectLinkedEntries(paths.PulumiHome, cancellationToken);
            }

            var previous = LocalStackPaths.TryGetAttributes(paths.Root);
            if (!create && previous is null)
            {
                throw new LocalStackException("No existing stack was found for this canonical workspace and service.");
            }

            if (previous is not null)
            {
                LocalStackPaths.RejectLinkedEntries(paths.Root, cancellationToken);
                if (create && Directory.EnumerateFileSystemEntries(paths.Root).Any(path => Path.GetFileName(path) != "operation.lock"))
                {
                    throw new LocalStackException("This stack already has local metadata. Reopen it or investigate incomplete state.");
                }
            }

            var docker = await LocalDockerTarget.ResolveAsync(cancellationToken).ConfigureAwait(false);
            var cli = await CheckPulumiVersionAsync(cancellationToken).ConfigureAwait(false);
            (string Key, string Value)? explicitCredential = passphraseFile is null ? null
                : await StackCredential.ResolveAsync(paths, realWorkspace, passphraseFile, create, cancellationToken).ConfigureAwait(false);
            LocalStackPaths.CreatePrivateDirectory(paths.State);
            var tools = Path.Combine(paths.State, "tools");
            LocalStackPaths.RequireOrdinaryDirectoryIfPresent(tools);
            LocalStackPaths.CreatePrivateDirectory(tools);
            var check = Path.Combine(tools, Guid.NewGuid().ToString("N"));

            string engineId;
            LocalStackPaths.CreatePrivateDirectory(check);
            try
            {
                engineId = await LocalDockerTarget.VerifyDaemonAsync(docker.Context, docker.Endpoint, check, cancellationToken)
                    .ConfigureAwait(false);
            }
            finally
            {
                Directory.Delete(check, recursive: true);
            }

            var enginePath = Path.Combine(paths.Root, "docker-engine");
            if (!create)
            {
                LocalStackPaths.RequireOrdinaryFile(enginePath);
                var recorded = await File.ReadAllTextAsync(enginePath, cancellationToken).ConfigureAwait(false);
                if (!engineId.Equals(recorded, StringComparison.Ordinal))
                {
                    throw new LocalStackException("The selected Docker engine differs from the engine recorded for this stack.");
                }

                var settings = Path.Combine(paths.Settings, $"Pulumi.{paths.Name}.yaml");
                LocalStackPaths.RequireOrdinaryFile(settings);
                LocalStackPaths.RequireOrdinaryFile(Path.Combine(paths.Settings, "Pulumi.yaml"));
                var checkpoint = Path.Combine(paths.Backend, ".pulumi", "stacks", Project, paths.Name + ".json");
                LocalStackPaths.RequireOrdinaryFile(checkpoint);
            }

            LocalStackPaths.CreatePrivateDirectory(Path.GetDirectoryName(paths.Root)!);
            LocalStackPaths.CreatePrivateDirectory(paths.Root);
            var lockPath = Path.Combine(paths.Root, "operation.lock");
            if (LocalStackPaths.TryGetAttributes(lockPath) is not null)
            {
                LocalStackPaths.RequireOrdinaryFile(lockPath);
            }

            using var operation = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            if (create && Directory.EnumerateFileSystemEntries(paths.Root).Any(path => path != lockPath))
            {
                throw new LocalStackException("This stack already has local metadata. Reopen it or investigate incomplete state.");
            }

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
                Program = PulumiFn.Create(static () => { }),
                SecretsProvider = "passphrase",
                EnvironmentVariables = new Dictionary<string, string?>
                {
                    ["PULUMI_BACKEND_URL"] = backendUri,
                    ["PULUMI_SKIP_UPDATE_CHECK"] = "true",
                    ["PULUMI_DISABLE_AUTOMATIC_PLUGIN_ACQUISITION"] = "true",
                    ["PULUMI_IGNORE_AMBIENT_PLUGINS"] = "true",
                    ["PULUMI_DISABLE_TELEMETRY"] = "true",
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

            await stack.PreviewAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
            if (create)
            {
                await File.WriteAllTextAsync(enginePath, engineId, cancellationToken).ConfigureAwait(false);
            }

            return new LocalStackPreview(paths.Name, paths.Backend, engineId, cli.Version!.ToString());
        }
        catch (CommandException)
        {
            throw new LocalStackException("Pulumi could not open or preview the local stack. Check the backend, stack metadata and original passphrase.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new LocalStackException("Local stack state, settings or credentials are inaccessible, unsupported, or already in use.");
        }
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
