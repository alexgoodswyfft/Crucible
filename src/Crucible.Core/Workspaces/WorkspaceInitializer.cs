namespace Crucible.Core.Workspaces;

public static class WorkspaceInitializer
{
    internal const string ManifestName = "crucible.json";

    public static string Initialize(string? directory, string invocationDirectory, CancellationToken cancellationToken = default)
    {
        return Initialize(directory, invocationDirectory, stream => stream.Write("{\n  \"schemaVersion\": 1,\n  \"services\": []\n}\n"u8), cancellationToken);
    }

    internal static string Initialize(string? directory, string invocationDirectory, Action<Stream> writeManifest, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var workspace = WorkspaceDirectory.Resolve(directory, invocationDirectory);
        var manifest = Path.Combine(workspace, ManifestName);

        RejectExistingManifest(workspace, manifest);
        if (HasEntries(workspace))
        {
            throw Occupied(workspace);
        }

        WriteNewManifest(workspace, manifest, writeManifest, cancellationToken);

        return workspace;
    }

    private static bool HasEntries(string workspace)
    {
        try
        {
            return Directory.EnumerateFileSystemEntries(workspace).Any();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new WorkspaceException("CRU-IO", workspace, "cannot list directory contents", "check directory access.");
        }
    }

    private static void RejectExistingManifest(string workspace, string manifest)
    {
        FileAttributes attributes;
        try
        {
            attributes = File.GetAttributes(manifest);
        }
        catch (FileNotFoundException)
        {
            return;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new WorkspaceException("CRU-IO", manifest, "cannot inspect the manifest path", "check directory access.");
        }

        WorkspaceDirectory.RejectLink(manifest, attributes);
        throw Occupied(workspace);
    }

    private static void WriteNewManifest(string workspace, string manifest, Action<Stream> writeManifest, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var ownsFile = false;
        try
        {
            using var stream = new FileStream(manifest, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            ownsFile = true;
            writeManifest(stream);
            cancellationToken.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException) when (ownsFile)
        {
            throw new WorkspaceException("CRU-CANCELLED", manifest, "initialization cancelled before completion", DeleteIncompleteManifest(manifest));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (!ownsFile)
            {
                RejectExistingManifest(workspace, manifest);
            }

            var action = ownsFile ? DeleteIncompleteManifest(manifest) : "check directory write access.";
            throw new WorkspaceException("CRU-IO", manifest, "could not write the workspace manifest", action);
        }
    }

    private static string DeleteIncompleteManifest(string manifest)
    {
        try
        {
            File.Delete(manifest);
            return "retry in an empty directory.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "the incomplete manifest could not be removed and may remain at this path. Inspect it before retrying.";
        }
    }

    private static WorkspaceException Occupied(string workspace)
    {
        return new WorkspaceException("CRU-CONFLICT", workspace, "target is not empty", "choose an empty directory.");
    }
}
