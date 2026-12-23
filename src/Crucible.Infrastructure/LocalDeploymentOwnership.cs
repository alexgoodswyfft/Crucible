namespace Crucible.Infrastructure;

internal sealed record LocalDeploymentOwnership(string DeploymentId, string? ImageId, string? ContainerId)
{
    public static string RecordPath(LocalStackPaths paths) => Path.Combine(paths.Root, "deployment-ownership");

    public static async Task<LocalDeploymentOwnership?> ReadAsync(LocalStackPaths paths, CancellationToken cancellationToken)
    {
        var path = RecordPath(paths);
        if (LocalStackPaths.TryGetAttributes(path) is null)
        {
            return null;
        }

        LocalStackPaths.RequireOrdinaryFile(path);
        var fields = (await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false)).Split('\n');
        if (fields is not [var deploymentId, var imageId, var containerId] ||
            !LocalDeploymentTarget.IsDeploymentId(deploymentId) || (imageId.Length > 0 && !IsImageId(imageId)) ||
            (containerId.Length > 0 && (!IsContainerId(containerId) || imageId.Length == 0)))
        {
            throw new LocalStackException("The retained deployment ownership record is invalid. Investigate the original local state before retrying.");
        }

        return new LocalDeploymentOwnership(deploymentId, imageId.Length == 0 ? null : imageId, containerId.Length == 0 ? null : containerId);
    }

    public static bool IsImageId(string? id) =>
        id is { Length: 71 } && id.StartsWith("sha256:", StringComparison.Ordinal) && IsContainerId(id[7..]);

    public static bool IsContainerId(string? id) =>
        id is { Length: 64 } && id.All(ch => char.IsAsciiDigit(ch) || ch is >= 'a' and <= 'f');

    public LocalDeploymentOwnership Merge(LocalDeploymentOwnership other) =>
        this.DeploymentId == other.DeploymentId
            ? new LocalDeploymentOwnership(this.DeploymentId, Match(this.ImageId, other.ImageId), Match(this.ContainerId, other.ContainerId))
            : throw Conflict();

    public void Save(LocalStackPaths paths) => LocalDeploymentTarget.WriteRecord(RecordPath(paths),
        $"{this.DeploymentId}\n{this.ImageId}\n{this.ContainerId}");

    private static string? Match(string? first, string? second) =>
        first is null || second is null || first == second ? first ?? second : throw Conflict();

    private static LocalStackException Conflict() =>
        new("The retained Docker resource IDs conflict with the Pulumi checkpoint. Investigate ownership before retrying.");
}
