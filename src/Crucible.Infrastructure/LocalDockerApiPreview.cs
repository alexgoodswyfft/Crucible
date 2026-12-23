using System.Text.Json;
using Crucible.Core.Workspaces;
using Pulumi;
using Pulumi.Automation;
using Pulumi.Automation.Commands.Exceptions;
using Pulumi.Automation.Exceptions;
using Pulumi.Docker;
using Pulumi.Docker.Inputs;

namespace Crucible.Infrastructure;

public sealed class LocalDockerApiPreview(string? passphraseFile = null) : ILocalApiPreview
{
    private const string ProviderVersion = "5.3.0";
    private const string StackLabel = "io.crucible.stack";
    private const string DeploymentLabel = "io.crucible.deployment";
    private const string Loopback = "127.0.0.1";
    private const int ApiPort = 8080;

    public Task<LocalApiPlan> PreviewAsync(string workspace, string service, CancellationToken cancellationToken) =>
        LocalAutomationStacks.WithPreviewStackAsync(workspace, service, passphraseFile, (stack, paths, docker, token) =>
            PreviewApiAsync(stack, paths, docker, workspace, service, token), cancellationToken);

    private static async Task<LocalApiPlan> PreviewApiAsync(WorkspaceStack stack, LocalStackPaths paths,
        VerifiedDockerTarget docker, string workspace, string service, CancellationToken cancellationToken)
    {
        LocalStackPaths.RequireOrdinaryFile(paths.Checkpoint);
        await using (var checkpoint = File.OpenRead(paths.Checkpoint))
        {
            using var data = await JsonDocument.ParseAsync(checkpoint, cancellationToken: cancellationToken).ConfigureAwait(false);
            RequireFreshDeployment(data.RootElement, stack.Name);
        }

        var plugins = await stack.Workspace.ListPluginsAsync(cancellationToken).ConfigureAwait(false);
        if (!plugins.Any(plugin => plugin.Kind == PluginKind.Resource && plugin.Name == "docker" && plugin.Version == ProviderVersion))
        {
            throw new LocalStackException($"Docker resource plugin {ProviderVersion} is required. Install it in Crucible's private Pulumi home and retry.");
        }

        var deploymentPath = Path.Combine(paths.Root, "deployment-id");
        var deploymentId = await ReadDeploymentIdAsync(deploymentPath, cancellationToken).ConfigureAwait(false);
        var imageName = $"crucible/{service}:{deploymentId}";
        var containerName = $"crucible-{deploymentId}";
        await RequireNoDockerMatchesAsync(docker.Context, paths.Name, imageName, containerName, cancellationToken).ConfigureAwait(false);

        var context = await StageAsync(workspace, service, paths.State, cancellationToken).ConfigureAwait(false);
        LocalApiPlan plan;
        try
        {
            var changes = new PreviewActions();
            try
            {
                await stack.PreviewAsync(new PreviewOptions
                {
                    Refresh = false,
                    Program = PulumiFn.Create(() => DefineProgram(docker.Endpoint, context.DirectoryPath, paths.Name,
                        deploymentId, imageName, containerName)),
                    OnEvent = @event =>
                    {
                        if (@event.ResourcePreEvent?.Metadata is { } step)
                        {
                            changes.Observe(step.Type, step.Urn, step.Op);
                        }
                    }
                }, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is CommandException or NoSummaryEventException or AggregateException)
            {
                cancellationToken.ThrowIfCancellationRequested();
                throw new LocalStackException($"The Pulumi Docker preview failed. Check plugin {ProviderVersion}, the selected local Docker engine and the managed API inputs, then retry.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            plan = new LocalApiPlan(paths.Name, deploymentId, docker.Context, docker.Engine,
                new(changes.ImageAction, imageName), new(changes.ContainerAction, containerName), Loopback, ApiPort);
        }
        catch
        {
            DisposeContext(context, cancellationToken);
            throw;
        }

        DisposeContext(context, cancellationToken);
        return plan;
    }

    private static void DisposeContext(LocalApiBuildContext context, CancellationToken cancellationToken)
    {
        try
        {
            context.Dispose();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw StagingCleanupFailure(cancellationToken);
        }
    }

    private static async Task<LocalApiBuildContext> StageAsync(string workspace, string service, string stagingRoot,
        CancellationToken cancellationToken)
    {
        try
        {
            return await LocalApiBuildContext.StageAsync(workspace, service, stagingRoot, cancellationToken).ConfigureAwait(false);
        }
        catch (AggregateException)
        {
            throw StagingCleanupFailure(cancellationToken);
        }
        catch (OperationCanceledException ex) when (ex.InnerException is AggregateException)
        {
            throw StagingCleanupFailure(cancellationToken);
        }
    }

    private static Exception StagingCleanupFailure(CancellationToken cancellationToken)
    {
        const string message = "Preview could not remove its staged inputs";
        const string action = "Close open handles and inspect the crucible-build-* directories in Crucible's private state directory.";
        return cancellationToken.IsCancellationRequested
            ? new WorkspaceException("CRU-CANCELLED", "preview", message, action)
            : new LocalStackException($"{message}. {action}");
    }

    internal static void RequireFreshDeployment(JsonElement state, string stackName)
    {
        if (state.ValueKind != JsonValueKind.Object || !state.TryGetProperty("version", out var version) ||
            version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var schema) || schema != 3 ||
            !state.TryGetProperty("checkpoint", out var checkpoint) || checkpoint.ValueKind != JsonValueKind.Object ||
            !checkpoint.TryGetProperty("stack", out var stack) || stack.ValueKind != JsonValueKind.String || stack.GetString() != stackName ||
            !checkpoint.TryGetProperty("latest", out var latest) || latest.ValueKind != JsonValueKind.Object ||
            !latest.TryGetProperty("manifest", out var manifest) || manifest.ValueKind != JsonValueKind.Object ||
            (latest.TryGetProperty("resources", out var resources) && !HasOnlyStackResource(resources)) ||
            (latest.TryGetProperty("pending_operations", out var pending) && !(pending.ValueKind == JsonValueKind.Array && pending.GetArrayLength() == 0)))
        {
            throw new LocalStackException("Preview requires a fresh deployment. Investigate existing or incomplete resources in this stack before retrying.");
        }
    }

    private static bool HasOnlyStackResource(JsonElement resources)
    {
        return resources.ValueKind == JsonValueKind.Array && resources.GetArrayLength() <= 1 &&
            resources.EnumerateArray().All(resource => resource.ValueKind == JsonValueKind.Object &&
                resource.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String &&
                type.GetString() == "pulumi:pulumi:Stack");
    }

    private static async Task<string> ReadDeploymentIdAsync(string path, CancellationToken cancellationToken)
    {
        if (LocalStackPaths.TryGetAttributes(path) is null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var plannedId = Guid.NewGuid().ToString("N");
            await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            // Once created, commit the small identity record even if cancellation has just been requested.
            await using var writer = new StreamWriter(file);
            await writer.WriteAsync(plannedId).ConfigureAwait(false);
            return plannedId;
        }

        LocalStackPaths.RequireOrdinaryFile(path);
        var stored = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        if (!Guid.TryParseExact(stored, "N", out var id) || id == Guid.Empty || stored != id.ToString("N"))
        {
            throw new LocalStackException("The stored deployment identity is invalid. Investigate the original local state before retrying.");
        }

        return stored;
    }

    private static async Task RequireNoDockerMatchesAsync(string context, string stackName, string imageName, string containerName,
        CancellationToken cancellationToken)
    {
        var ownerFilter = $"label={StackLabel}={stackName}";
        foreach (var (kind, filter) in new (string Kind, string Filter)[]
                 {
                     ("container", ownerFilter), ("image", ownerFilter),
                     ("container", $"name=^/{containerName}$"), ("image", $"reference={imageName}")
                 })
        {
            var match = await LocalTool.ReadAsync("docker",
                ["--context", context, kind, "ls", "--all", "--filter", filter, "--format", "{{.ID}}"],
                cancellationToken).ConfigureAwait(false);
            if (match.Length > 0)
            {
                throw new LocalStackException("Preview requires a fresh deployment. Investigate the matching image or container on the selected Docker engine.");
            }
        }
    }

    private static void DefineProgram(string endpoint, string buildDirectory, string stackName, string deploymentId,
        string imageName, string containerName)
    {
        var provider = new Provider("local-docker", new ProviderArgs { Host = endpoint },
            new CustomResourceOptions { Version = ProviderVersion });
        var image = new Image(PreviewActions.ImageName, new ImageArgs
        {
            ImageName = imageName,
            Build = new DockerBuildArgs
            {
                Context = buildDirectory,
                Dockerfile = Path.Combine(buildDirectory, "Dockerfile"),
                Args =
                {
                    ["CRUCIBLE_STACK"] = stackName,
                    ["CRUCIBLE_DEPLOYMENT"] = deploymentId
                }
            },
            BuildOnPreview = false,
            SkipPush = true
        }, new CustomResourceOptions { Provider = provider });

        _ = new Container(PreviewActions.ContainerName, new ContainerArgs
        {
            Name = containerName,
            Image = image.RepoDigest,
            Labels =
            {
                new ContainerLabelArgs { Label = StackLabel, Value = stackName },
                new ContainerLabelArgs { Label = DeploymentLabel, Value = deploymentId }
            },
            Ports = { new ContainerPortArgs { Internal = ApiPort, Ip = Loopback, Protocol = "tcp" } }
        }, new CustomResourceOptions { Provider = provider });
    }
}
