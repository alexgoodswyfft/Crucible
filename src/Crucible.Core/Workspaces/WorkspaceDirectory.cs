namespace Crucible.Core.Workspaces;

internal static class WorkspaceDirectory
{
    internal const string ManifestName = "crucible.json";

    public static string ManifestLocation(string field)
    {
        return $"{ManifestName} {field}";
    }

    public static string Resolve(string? directory, string invocationDirectory)
    {
        string path;
        try
        {
            var selected = directory ?? ".";
            ArgumentException.ThrowIfNullOrEmpty(selected, nameof(directory));
            path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(selected, invocationDirectory));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new WorkspaceException("CRU-PATH", "workspace directory", "invalid directory path", "choose an existing directory.");
        }

        var ancestors = new Stack<DirectoryInfo>();
        for (DirectoryInfo? entry = new(path); entry is not null; entry = entry.Parent)
        {
            ancestors.Push(entry);
        }

        foreach (var ancestor in ancestors)
        {
            var attributes = ReadDirectoryAttributes(ancestor.FullName);
            RejectLink(ancestor.FullName, attributes);

            if ((attributes & FileAttributes.Directory) == 0)
            {
                throw new WorkspaceException("CRU-IO", ancestor.FullName, "path is not a directory", "choose an existing directory.");
            }
        }

        return path;
    }

    public static void RejectLink(string path, FileAttributes attributes, string? location = null)
    {
        if ((attributes & FileAttributes.ReparsePoint) != 0)
        {
            throw new WorkspaceException("CRU-PATH", location ?? path, "symbolic links and reparse points are unsupported", "choose an ordinary path.");
        }
    }

    private static FileAttributes ReadDirectoryAttributes(string path)
    {
        try
        {
            return File.GetAttributes(path);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new WorkspaceException("CRU-IO", path, "directory does not exist", "choose an existing directory.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new WorkspaceException("CRU-IO", path, "cannot inspect directory", "check directory access.");
        }
    }
}
