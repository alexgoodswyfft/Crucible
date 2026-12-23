using System.Globalization;
using System.Text.Json;

namespace Crucible.Infrastructure;

internal sealed class LocalDeploymentDocker(VerifiedDockerTarget docker, string stack, string service)
{
    private static readonly IReadOnlyDictionary<string, string> ExplicitHostEnvironment = new Dictionary<string, string>
    {
        ["DOCKER_CONTEXT"] = string.Empty
    };

    public async Task RequireAbsentAsync(LocalDeploymentTarget? target, CancellationToken cancellationToken)
    {
        var (containers, tags) = await this.ReadInventoryAsync(target, null, cancellationToken).ConfigureAwait(false);
        if (containers.Count > 0 || tags.Count > 0)
        {
            throw new LocalStackException("Matching Docker resources already exist. Destroy the existing deployment if ownership is intact, or investigate before retrying.");
        }
    }

    public async Task<(bool HasContainer, bool HasTag, int? Port)> VerifyAsync(LocalDeploymentTarget target,
        LocalDeploymentOwnership ownership, bool requireBinding, CancellationToken cancellationToken)
    {
        var (containers, tags) = await this.ReadInventoryAsync(target, ownership.ContainerId, cancellationToken).ConfigureAwait(false);
        RequireKnownInventory(containers, tags, target, ownership);

        var hasTag = tags.Contains(target.ImageName);
        if (hasTag)
        {
            using var image = await this.InspectAsync("image", target.ImageName,
                "{{json .Id}},{{json .Config.Labels}}", cancellationToken).ConfigureAwait(false);
            if (image.RootElement[0].GetString() != ownership.ImageId || !HasLabels(image.RootElement[1], target))
            {
                throw TagConflict(target);
            }
        }

        int? port = null;
        if (containers.Count > 0)
        {
            using var container = await this.InspectAsync("container", ownership.ContainerId!,
                "{{json .Id}},{{json .Name}},{{json .Image}},{{json .Config.Labels}},{{json .State.Running}},{{json .NetworkSettings.Ports}}",
                cancellationToken).ConfigureAwait(false);
            var data = container.RootElement;
            if (data[0].GetString() != ownership.ContainerId || data[1].GetString() != "/" + target.ContainerName ||
                data[2].GetString() != ownership.ImageId || !HasLabels(data[3], target))
            {
                throw new LocalStackException($"Docker container {target.ContainerName} does not match the recorded IDs, name or owner labels. Investigate the container before retrying cleanup.");
            }

            if (requireBinding && data[4].ValueKind == JsonValueKind.True)
            {
                port = ReadLoopbackPort(data[5]);
            }
        }

        return (containers.Count > 0, hasTag, port);
    }

    public async Task RemoveTagAsync(LocalDeploymentTarget target, LocalDeploymentOwnership ownership,
        Action<bool, bool> reportInventory, CancellationToken cancellationToken)
    {
        // Recheck the exact tag after Pulumi has finished and immediately before changing it.
        var (hasContainer, hasTag, _) = await this.VerifyAsync(target, ownership, false, cancellationToken).ConfigureAwait(false);
        reportInventory(hasContainer, hasTag);
        if (hasContainer)
        {
            throw new LocalStackException($"Docker still reports the owned container {ownership.ContainerId}. Inspect the retained stack before retrying.");
        }

        if (hasTag)
        {
            var (exitCode, _) = await LocalTool.RunAsync("docker",
                ["--host", docker.Endpoint, "image", "rm", "--no-prune", target.ImageName],
                cancellationToken, environment: ExplicitHostEnvironment).ConfigureAwait(false);
            if (exitCode != 0)
            {
                throw new LocalStackException($"Docker did not remove the owned tag {target.ImageName} (exit {exitCode}). Inspect it and retry cleanup.");
            }
        }
    }

    internal static void RequireKnownInventory(IReadOnlySet<string> containers, IReadOnlySet<string> tags,
        LocalDeploymentTarget target, LocalDeploymentOwnership ownership)
    {
        if (ownership.ImageId is null && tags.Contains(target.ImageName))
        {
            throw TagConflict(target);
        }

        if (containers.Any(id => id != ownership.ContainerId) || tags.Any(tag => tag != target.ImageName))
        {
            throw Conflict();
        }
    }

    internal static int? ReadLoopbackPort(JsonElement ports)
    {
        if (ports.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var mapping = ports.EnumerateObject().Where(property => property.Value.ValueKind != JsonValueKind.Null).ToArray();
        if (mapping is [var port] && port.NameEquals("8080/tcp") && port.Value.ValueKind == JsonValueKind.Array &&
            port.Value.GetArrayLength() == 1 && LocalDeploymentCheckpoint.String(port.Value[0], "HostIp") == LocalDockerApiProgram.Loopback &&
            int.TryParse(LocalDeploymentCheckpoint.String(port.Value[0], "HostPort"), NumberStyles.None, CultureInfo.InvariantCulture,
                out var number) && number is > 0 and <= 65535)
        {
            return number;
        }

        return null;
    }

    private async Task<(HashSet<string> Containers, HashSet<string> Tags)> ReadInventoryAsync(LocalDeploymentTarget? target,
        string? containerId, CancellationToken cancellationToken)
    {
        var engine = await this.ReadAsync(["info", "--format", "{{.ID}}"], cancellationToken).ConfigureAwait(false);
        if (engine != docker.Engine)
        {
            throw new LocalStackException("The selected Docker endpoint no longer identifies the verified engine.");
        }

        var filter = $"label={LocalDockerApiProgram.StackLabel}={stack}";
        var containers = new HashSet<string>(await this.ListAsync("container", filter, "{{.ID}}", cancellationToken).ConfigureAwait(false),
            StringComparer.Ordinal);
        var matchingTags = await this.ListAsync("image", filter, "{{.Repository}}:{{.Tag}}", cancellationToken).ConfigureAwait(false);
        var tags = new HashSet<string>(StringComparer.Ordinal);
        var repository = $"crucible/{service}:";
        foreach (var tag in matchingTags.Where(tag => tag.StartsWith(repository, StringComparison.Ordinal)))
        {
            var deployment = tag[repository.Length..];
            if (LocalDeploymentTarget.IsDeploymentId(deployment))
            {
                using var image = await this.InspectAsync("image", tag, "{{json .Config.Labels}}", cancellationToken).ConfigureAwait(false);
                var recorded = LocalDeploymentCheckpoint.String(image.RootElement[0], LocalDockerApiProgram.DeploymentLabel);
                if (!LocalDeploymentTarget.IsDeploymentId(recorded) || deployment == recorded)
                {
                    tags.Add(tag);
                }
            }
        }

        if (target is not null)
        {
            containers.UnionWith(await this.ListAsync("container", $"name=^/{target.ContainerName}$", "{{.ID}}", cancellationToken).ConfigureAwait(false));
            tags.UnionWith(await this.ListAsync("image", $"reference={target.ImageName}", "{{.Repository}}:{{.Tag}}", cancellationToken).ConfigureAwait(false));
        }

        if (containerId is not null)
        {
            containers.UnionWith(await this.ListAsync("container", $"id={containerId}", "{{.ID}}", cancellationToken).ConfigureAwait(false));
        }

        return (containers, tags);
    }

    private async Task<string[]> ListAsync(string kind, string filter, string format, CancellationToken cancellationToken) =>
        (await this.ReadAsync([kind, "ls", "--all", "--no-trunc", "--filter", filter, "--format", format],
            cancellationToken).ConfigureAwait(false)).Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private async Task<JsonDocument> InspectAsync(string kind, string name, string fields, CancellationToken cancellationToken) =>
        JsonDocument.Parse(await this.ReadAsync([kind, "inspect", "--format", "[" + fields + "]", name],
            cancellationToken).ConfigureAwait(false));

    private Task<string> ReadAsync(string[] arguments, CancellationToken cancellationToken) =>
        LocalTool.ReadAsync("docker", ["--host", docker.Endpoint, .. arguments], cancellationToken, environment: ExplicitHostEnvironment);

    private static bool HasLabels(JsonElement labels, LocalDeploymentTarget target) =>
        LocalDeploymentCheckpoint.String(labels, LocalDockerApiProgram.StackLabel) == target.Stack &&
        LocalDeploymentCheckpoint.String(labels, LocalDockerApiProgram.DeploymentLabel) == target.Id;

    private static LocalStackException Conflict() =>
        new("Docker resource IDs, names, or owner labels do not match the recorded deployment. Investigate the matching resources before retrying cleanup.");

    private static LocalStackException TagConflict(LocalDeploymentTarget target) =>
        new($"Docker tag {target.ImageName} does not match the recorded image ID or owner labels. Investigate the tag before retrying cleanup.");
}
