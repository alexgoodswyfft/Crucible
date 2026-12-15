namespace Crucible.Core.Workspaces;

internal sealed class ServicePath
{
    private static readonly EnumerationOptions MatchEntry = new()
    {
        AttributesToSkip = 0,
        IgnoreInaccessible = false,
        MatchCasing = MatchCasing.CaseInsensitive
    };

    private readonly string[] _components;

    private ServicePath(string[] components)
    {
        this._components = components;
    }

    public static bool IsPortableComponent(string value)
    {
        if (value.Length is 0 or > 63 || !char.IsAsciiLetterLower(value[0]) || !IsLowerAlphanumeric(value[^1]))
        {
            return false;
        }

        return value.All(c => IsLowerAlphanumeric(c) || c == '-') && !IsDeviceName(value);
    }

    public static ServicePath Resolve(string workspace, string path, string field)
    {
        var location = WorkspaceDirectory.ManifestLocation(field);
        var components = path.Split('/');
        if (!components.All(IsPortableComponent))
        {
            throw new WorkspaceException("CRU-PATH", location, "invalid portable service path", "use slash-separated lowercase portable names without traversal or device names.");
        }

        string relative;
        try
        {
            relative = Path.GetRelativePath(workspace, Path.GetFullPath(path, workspace));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new WorkspaceException("CRU-PATH", location, "service path cannot be resolved", "choose a shorter valid path within the workspace.");
        }

        if (Path.IsPathRooted(relative) || relative.Split(Path.DirectorySeparatorChar).Contains("..", StringComparer.Ordinal))
        {
            throw new WorkspaceException("CRU-PATH", location, "service path is outside the workspace", "choose a directory inside the workspace.");
        }

        return new ServicePath(components);
    }

    public void VerifyDirectory(string workspace, string field)
    {
        var location = WorkspaceDirectory.ManifestLocation(field);
        var directory = new DirectoryInfo(workspace);
        foreach (var component in this._components)
        {
            try
            {
                var matchingCase = false;
                FileSystemInfo? exactEntry = null;
                foreach (var entry in directory.EnumerateFileSystemInfos(component, MatchEntry))
                {
                    if (string.Equals(entry.Name, component, StringComparison.Ordinal))
                    {
                        exactEntry = entry;
                        break;
                    }

                    matchingCase = true;
                }

                if (exactEntry is null)
                {
                    if (matchingCase)
                    {
                        throw new WorkspaceException("CRU-PATH", location, $"directory component \"{component}\" has different casing on disk", "match the manifest path with the directory's exact portable spelling.");
                    }

                    throw new WorkspaceException("CRU-IO", location, $"directory component \"{component}\" does not exist", "restore the registered directory or correct its declared path.");
                }

                WorkspaceDirectory.RejectLink(exactEntry.FullName, exactEntry.Attributes, location);
                if (exactEntry is not DirectoryInfo child)
                {
                    throw new WorkspaceException("CRU-IO", location, $"path component \"{component}\" is not a directory", "point the service to an ordinary directory.");
                }

                directory = child;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new WorkspaceException("CRU-IO", location, $"cannot inspect directory component \"{component}\"", "check directory access.");
            }
        }
    }

    private static bool IsLowerAlphanumeric(char value)
    {
        return char.IsAsciiLetterLower(value) || char.IsAsciiDigit(value);
    }

    private static bool IsDeviceName(string value)
    {
        return value is "con" or "prn" or "aux" or "nul"
            || (value.Length == 4 && value[3] is >= '1' and <= '9'
                && (value.StartsWith("com", StringComparison.Ordinal) || value.StartsWith("lpt", StringComparison.Ordinal)));
    }

    internal sealed class Declarations
    {
        // Each node represents one component under its parent, with zero representing the workspace root.
        private readonly Dictionary<(int Parent, string Component), int> _nodes = [];
        private readonly HashSet<int> _endpoints = [];

        public bool Add(ServicePath path)
        {
            var parent = 0;
            var addedNode = false;
            foreach (var component in path._components)
            {
                if (this._endpoints.Contains(parent))
                {
                    return false;
                }

                var key = (parent, component);
                if (!this._nodes.TryGetValue(key, out var node))
                {
                    node = this._nodes.Count + 1;
                    this._nodes.Add(key, node);
                    addedNode = true;
                }

                parent = node;
            }

            // An existing node here means either the same path or an ancestor of another service.
            return addedNode && this._endpoints.Add(parent);
        }
    }
}
