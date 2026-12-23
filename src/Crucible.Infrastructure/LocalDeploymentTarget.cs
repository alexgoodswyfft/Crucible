namespace Crucible.Infrastructure;

internal sealed record LocalDeploymentTarget(string Stack, string Service, string Id)
{
    public string ImageName => $"crucible/{this.Service}:{this.Id}";

    public string ContainerName => $"crucible-{this.Id}";

    public static bool IsDeploymentId(string? value) =>
        Guid.TryParseExact(value, "N", out var id) && id != Guid.Empty && value == id.ToString("N");

    public static string IdentityPath(LocalStackPaths paths) => Path.Combine(paths.Root, "deployment-id");

    public static async Task<string?> ReadIdAsync(LocalStackPaths paths, CancellationToken cancellationToken)
    {
        var path = IdentityPath(paths);
        if (LocalStackPaths.TryGetAttributes(path) is null)
        {
            return null;
        }

        LocalStackPaths.RequireOrdinaryFile(path);
        var stored = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        return IsDeploymentId(stored) ? stored
            : throw new LocalStackException("The stored deployment identity is invalid. Investigate the original local state before retrying.");
    }

    public static async Task<LocalDeploymentTarget> GetOrCreateAsync(LocalStackPaths paths, string service,
        CancellationToken cancellationToken)
    {
        var id = await ReadIdAsync(paths, cancellationToken).ConfigureAwait(false);
        if (id is null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            id = Guid.NewGuid().ToString("N");
            WriteRecord(IdentityPath(paths), id);
        }

        return new LocalDeploymentTarget(paths.Name, service, id);
    }

    // A crash before the rename keeps the previous record and leaves the checkpoint available.
    public static void WriteRecord(string path, string text)
    {
        var temporary = path + ".tmp";
        if (LocalStackPaths.TryGetAttributes(temporary) is not null)
        {
            LocalStackPaths.RequireOrdinaryFile(temporary);
        }

        using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            file.Write(System.Text.Encoding.UTF8.GetBytes(text));
            file.Flush(flushToDisk: true);
        }

        File.Move(temporary, path, overwrite: true);
    }
}
