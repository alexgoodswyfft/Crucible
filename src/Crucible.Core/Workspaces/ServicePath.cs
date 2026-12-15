namespace Crucible.Core.Workspaces;

internal sealed class ServicePath
{
    private static readonly EnumerationOptions ListEntries = new()
    {
        AttributesToSkip = 0,
        IgnoreInaccessible = false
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
        private readonly PathComponent _root = new("");

        public bool Add(ServicePath path)
        {
            var parent = this._root;
            var addedComponent = false;
            foreach (var component in path._components)
            {
                if (parent.IsService)
                {
                    return false;
                }

                if (!parent.Children.TryGetValue(component, out var child))
                {
                    child = new PathComponent(component);
                    parent.Children.Add(component, child);
                    addedComponent = true;
                }

                parent = child;
            }

            if (!addedComponent)
            {
                // An existing node is either the same path or an ancestor of another service.
                return false;
            }

            parent.IsService = true;
            return true;
        }

        public void VerifyDirectory(ServicePath path, string workspace, string field)
        {
            var location = WorkspaceDirectory.ManifestLocation(field);
            var parent = this._root;
            var directory = workspace;
            foreach (var component in path._components)
            {
                try
                {
                    parent.FindEntries(directory);
                    var child = parent.Children[component];
                    if (child.ExactPath is not { } exactPath)
                    {
                        if (child.HasCasingMismatch)
                        {
                            throw new WorkspaceException("CRU-PATH", location, $"directory component \"{component}\" has different casing on disk", "match the manifest path with the directory's exact portable spelling.");
                        }

                        throw new WorkspaceException("CRU-IO", location, $"directory component \"{component}\" does not exist", "restore the registered directory or correct its declared path.");
                    }

                    var attributes = File.GetAttributes(exactPath);
                    WorkspaceDirectory.RejectLink(exactPath, attributes, location);
                    if ((attributes & FileAttributes.Directory) == 0)
                    {
                        throw new WorkspaceException("CRU-IO", location, $"path component \"{component}\" is not a directory", "point the service to an ordinary directory.");
                    }

                    parent = child;
                    directory = exactPath;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    throw new WorkspaceException("CRU-IO", location, $"cannot inspect directory component \"{component}\"", "check directory access.");
                }
            }
        }

        private sealed class PathComponent(string name)
        {
            private bool _entriesRead;

            public string Name { get; } = name;

            public Dictionary<string, PathComponent> Children { get; } = new(StringComparer.OrdinalIgnoreCase);

            public bool IsService { get; set; }

            public string? ExactPath { get; private set; }

            public bool HasCasingMismatch { get; private set; }

            public void FindEntries(string directory)
            {
                if (this._entriesRead)
                {
                    return;
                }

                // Store matches only for declared children. Each parent is scanned at most once.
                var remaining = this.Children.Count;
                foreach (var entry in Directory.EnumerateFileSystemEntries(directory, "*", ListEntries))
                {
                    var existingName = Path.GetFileName(entry);
                    if (!this.Children.TryGetValue(existingName, out var child))
                    {
                        continue;
                    }

                    if (!string.Equals(existingName, child.Name, StringComparison.Ordinal))
                    {
                        child.HasCasingMismatch = true;
                        continue;
                    }

                    child.ExactPath = entry;
                    if (--remaining == 0)
                    {
                        break;
                    }
                }

                this._entriesRead = true;
            }
        }
    }
}
