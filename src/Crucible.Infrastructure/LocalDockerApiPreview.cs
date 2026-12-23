using System.Text.Json;
using Crucible.Core.Workspaces;
using Pulumi.Automation;
using Pulumi.Automation.Commands.Exceptions;
using Pulumi.Automation.Exceptions;

namespace Crucible.Infrastructure;

public sealed class LocalDockerApiPreview(string? passphraseFile = null) : ILocalApiPreview
{
    public Task<LocalApiPlan> PreviewAsync(string workspace, string service, CancellationToken cancellationToken) =>
        LocalAutomationStacks.WithDeploymentStackAsync(workspace, service, passphraseFile, (stack, paths, docker, token) =>
            PreviewApiAsync(stack, paths, docker, workspace, service, token), cancellationToken);

    private static async Task<LocalApiPlan> PreviewApiAsync(WorkspaceStack stack, LocalStackPaths paths,
        VerifiedDockerTarget docker, string workspace, string service, CancellationToken cancellationToken)
    {
        using (var state = await LocalDeploymentCheckpoint.ReadAsync(paths, cancellationToken).ConfigureAwait(false))
        {
            RequireFreshDeployment(state.RootElement, stack.Name);
        }

        if (LocalStackPaths.TryGetAttributes(LocalDeploymentOwnership.RecordPath(paths)) is not null)
        {
            throw new LocalStackException("Preview requires a fresh deployment. Destroy the preceding deployment attempt before retrying.");
        }

        await LocalDockerApiProgram.RequirePluginAsync(stack, cancellationToken).ConfigureAwait(false);
        var target = await LocalDeploymentTarget.GetOrCreateAsync(paths, service, cancellationToken).ConfigureAwait(false);
        await new LocalDeploymentDocker(docker, paths.Name, service).RequireAbsentAsync(target, cancellationToken).ConfigureAwait(false);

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
                    Program = LocalDockerApiProgram.Create(docker.Endpoint, context.DirectoryPath, target),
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
                throw new LocalStackException($"The Pulumi Docker preview failed. Check plugin {LocalDockerApiProgram.ProviderVersion}, the selected local Docker engine and the managed API inputs, then retry.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            plan = new LocalApiPlan(paths.Name, target.Id, docker.Context, docker.Engine,
                new(changes.ImageAction, target.ImageName), new(changes.ContainerAction, target.ContainerName),
                LocalDockerApiProgram.Loopback, LocalDockerApiProgram.ApiPort);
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

    internal static void RequireFreshDeployment(JsonElement state, string stackName) =>
        LocalDeploymentCheckpoint.RequireFresh(state, stackName);
}
