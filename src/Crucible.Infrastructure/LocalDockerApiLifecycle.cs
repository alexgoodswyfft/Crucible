using System.Text.Json;
using Crucible.Core.Workspaces;
using Pulumi.Automation;
using Pulumi.Automation.Commands.Exceptions;
using Pulumi.Automation.Exceptions;

namespace Crucible.Infrastructure;

public sealed class LocalDockerApiLifecycle(string? passphraseFile = null)
{
    public Task<LocalApiDeployment> ApplyAsync(string workspace, string service, CancellationToken cancellationToken = default) =>
        LocalAutomationStacks.WithDeploymentStackAsync(workspace, service, passphraseFile, (stack, paths, docker, token) =>
            ApplyAsync(stack, paths, docker, workspace, service, token), cancellationToken);

    public async Task DestroyAsync(string workspace, string service, CancellationToken cancellationToken = default)
    {
        var resources = " Docker resource status could not be confirmed.";
        try
        {
            await LocalAutomationStacks.WithDestroyStackAsync(workspace, service, passphraseFile,
                async (stack, paths, docker, token) =>
                {
                    await DestroyOwnedAsync(stack, paths, docker, service, status => resources = status, token).ConfigureAwait(false);
                    return true;
                },
                async (paths, docker, token) =>
                {
                    await new LocalDeploymentDocker(docker, paths.Name, service).RequireAbsentAsync(null, token).ConfigureAwait(false);
                    return true;
                }, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsOperationalFailure(ex) && cancellationToken.IsCancellationRequested)
        {
            throw new WorkspaceException("CRU-CANCELLED", "local teardown", "teardown was cancelled",
                $"inspect the selected Docker engine and retained ownership evidence before retrying.{resources}");
        }
    }

    private static async Task<LocalApiDeployment> ApplyAsync(WorkspaceStack stack, LocalStackPaths paths, VerifiedDockerTarget docker,
        string workspace, string service, CancellationToken cancellationToken)
    {
        using (var state = await LocalDeploymentCheckpoint.ReadAsync(paths, cancellationToken).ConfigureAwait(false))
        {
            LocalDeploymentCheckpoint.RequireFresh(state.RootElement, stack.Name);
        }

        if (LocalStackPaths.TryGetAttributes(LocalDeploymentOwnership.RecordPath(paths)) is not null)
        {
            throw new LocalStackException("A prior deployment attempt still has ownership evidence. Destroy it before trying to deploy again.");
        }

        var target = await LocalDeploymentTarget.GetOrCreateAsync(paths, service, cancellationToken).ConfigureAwait(false);
        var engine = new LocalDeploymentDocker(docker, paths.Name, service);
        await engine.RequireAbsentAsync(target, cancellationToken).ConfigureAwait(false);
        await LocalDockerApiProgram.RequirePluginAsync(stack, cancellationToken).ConfigureAwait(false);
        var context = await StageAsync(workspace, service, paths.State, cancellationToken).ConfigureAwait(false);
        var attempted = false;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            new LocalDeploymentOwnership(target.Id, null, null).Save(paths);
            attempted = true;
            await stack.UpAsync(new UpOptions
            {
                Refresh = false,
                Program = LocalDockerApiProgram.Create(docker.Endpoint, context.DirectoryPath, target)
            }, cancellationToken).ConfigureAwait(false);

            using var state = await LocalDeploymentCheckpoint.ReadAsync(paths, cancellationToken).ConfigureAwait(false);
            var (ownership, _) = LocalDeploymentCheckpoint.ReadOwnership(state.RootElement, stack.Name, docker.Endpoint, target);
            ownership.Save(paths);
            var (hasContainer, hasTag, port) = await engine.VerifyAsync(target, ownership, true, cancellationToken).ConfigureAwait(false);
            if (!hasContainer || !hasTag || port is null)
            {
                throw new LocalStackException("Docker did not confirm the expected image, container and assigned IPv4 loopback binding.");
            }

            context.Dispose();
            cancellationToken.ThrowIfCancellationRequested();
            return new LocalApiDeployment(ownership.ImageId!, ownership.ContainerId!, target.ImageName, LocalDockerApiProgram.Loopback, port.Value);
        }
        catch (Exception ex) when (IsOperationalFailure(ex))
        {
            var staging = DisposeAfterApplyFailure(context);
            var cleanup = attempted
                ? await TryCleanFailedApplyAsync(stack, paths, docker, target).ConfigureAwait(false)
                : "Docker apply did not start.";
            if (cancellationToken.IsCancellationRequested)
            {
                throw new WorkspaceException("CRU-CANCELLED", "local deployment", "deployment was cancelled", $"{cleanup}{staging}");
            }

            var failure = ex switch
            {
                LocalStackException local => local.Message,
                IOException or UnauthorizedAccessException or JsonException =>
                    "Local deployment state or staged build files could not be accessed or verified.",
                _ => "Pulumi Docker apply failed. Check the selected local engine and managed API inputs."
            };
            throw new LocalStackException($"{failure} {cleanup}{staging}");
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
            throw new LocalStackException("Could not stage the API inputs or remove the temporary build directory. Inspect crucible-build-* in Crucible's private state.");
        }
        catch (OperationCanceledException ex) when (ex.InnerException is AggregateException)
        {
            throw new WorkspaceException("CRU-CANCELLED", "local deployment", "staging was cancelled",
                "inspect crucible-build-* in Crucible's private state for possible remaining files.");
        }
    }

    private static string DisposeAfterApplyFailure(LocalApiBuildContext context)
    {
        try
        {
            context.Dispose();
            return string.Empty;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return " Staged build files may remain in Crucible's private state directory. Close handles and inspect the crucible-build-* directories.";
        }
    }

    private static async Task<string> TryCleanFailedApplyAsync(WorkspaceStack stack, LocalStackPaths paths, VerifiedDockerTarget docker,
        LocalDeploymentTarget target)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        try
        {
            await DestroyOwnedAsync(stack, paths, docker, target.Service, null, timeout.Token).ConfigureAwait(false);
            return "Cleanup confirmed the deployment's Docker resources are absent.";
        }
        catch (Exception ex) when (IsOperationalFailure(ex))
        {
            var details = ex is LocalStackException local ? $" {local.Message}" : string.Empty;
            return $"Cleanup could not be confirmed. Stack {paths.Name} retains ownership evidence. Container {target.ContainerName} or tag {target.ImageName} may remain.{details} Retry destroy when ownership is intact.";
        }
    }

    private static async Task DestroyOwnedAsync(WorkspaceStack stack, LocalStackPaths paths, VerifiedDockerTarget docker,
        string service, Action<string>? reportResources, CancellationToken cancellationToken)
    {
        var plannedId = await LocalDeploymentTarget.ReadIdAsync(paths, cancellationToken).ConfigureAwait(false);
        var target = ReadTarget(plannedId);
        var retained = await LocalDeploymentOwnership.ReadAsync(paths, cancellationToken).ConfigureAwait(false);
        target ??= ReadTarget(retained?.DeploymentId);
        using var state = await LocalDeploymentCheckpoint.ReadAsync(paths, cancellationToken).ConfigureAwait(false);
        var engine = new LocalDeploymentDocker(docker, paths.Name, service);
        if (target is null)
        {
            LocalDeploymentCheckpoint.RequireFresh(state.RootElement, stack.Name);
            await engine.RequireAbsentAsync(null, cancellationToken).ConfigureAwait(false);
            return;
        }

        LocalDeploymentOwnership ownership;
        bool requiresDestroy;
        try
        {
            var result = LocalDeploymentCheckpoint.ReadOwnership(state.RootElement, stack.Name, docker.Endpoint, target);
            requiresDestroy = result.RequiresDestroy;
            ownership = retained is null ? result.Ownership : retained.Merge(result.Ownership);
        }
        catch (LocalStackException ex)
        {
            throw new LocalStackException(ex.Message + DescribeResources(target));
        }

        var (hadContainer, hadTag, _) = await engine.VerifyAsync(target, ownership, false, cancellationToken).ConfigureAwait(false);
        reportResources?.Invoke(DescribeResources(target, hadContainer, hadTag));
        if (!requiresDestroy && retained is null)
        {
            return;
        }

        // Destroy removes the checkpoint's resource IDs. Keep a verified copy for split or interrupted teardown.
        cancellationToken.ThrowIfCancellationRequested();
        ownership.Save(paths);
        if (requiresDestroy)
        {
            await LocalDockerApiProgram.RequirePluginAsync(stack, cancellationToken).ConfigureAwait(false);
            try
            {
                await stack.DestroyAsync(new DestroyOptions { Refresh = false }, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is CommandException or NoSummaryEventException or AggregateException)
            {
                cancellationToken.ThrowIfCancellationRequested();
                throw new LocalStackException($"Pulumi teardown did not complete. Stack {paths.Name} retains ownership evidence." +
                    DescribeResources(target, hadContainer, hadTag));
            }
        }

        using var final = await LocalDeploymentCheckpoint.ReadAsync(paths, cancellationToken).ConfigureAwait(false);
        LocalDeploymentCheckpoint.RequireFresh(final.RootElement, stack.Name);
        await engine.RemoveTagAsync(target, ownership,
            (containerPresent, tagPresent) => reportResources?.Invoke(DescribeResources(target, containerPresent, tagPresent)), cancellationToken)
            .ConfigureAwait(false);
        var (hasContainer, hasTag, _) = await engine.VerifyAsync(target, ownership, false, cancellationToken).ConfigureAwait(false);
        reportResources?.Invoke(DescribeResources(target, hasContainer, hasTag));
        if (hasContainer || hasTag)
        {
            throw new LocalStackException($"Docker still reports resources for stack {paths.Name}. Investigate the retained ownership evidence before retrying." +
                DescribeResources(target, hasContainer, hasTag));
        }

        cancellationToken.ThrowIfCancellationRequested();
        File.Delete(LocalDeploymentTarget.IdentityPath(paths));
        File.Delete(LocalDeploymentOwnership.RecordPath(paths));

        LocalDeploymentTarget? ReadTarget(string? id)
        {
            if (id is null)
            {
                return null;
            }

            var knownTarget = new LocalDeploymentTarget(paths.Name, service, id);
            reportResources?.Invoke(DescribeResources(knownTarget));
            return knownTarget;
        }
    }

    private static string DescribeResources(LocalDeploymentTarget target, bool? hasContainer = null, bool? hasTag = null) =>
        $" Container {target.ContainerName} {(hasContainer is false ? "was confirmed absent" : "may remain")}." +
        $" Application tag {target.ImageName} {(hasTag is false ? "was confirmed absent" : "may remain")}.";

    private static bool IsOperationalFailure(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or JsonException or LocalStackException or CommandException or
            NoSummaryEventException or AggregateException or OperationCanceledException;
}
