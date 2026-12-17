namespace Crucible.Core.Tests;

internal static class WorkspaceFiles
{
    public static string RelativePath(string directory, string path)
    {
        return Path.GetRelativePath(directory, path).Replace(Path.DirectorySeparatorChar, '/');
    }

    public static (string Path, string? Bytes)[] Snapshot(string directory)
    {
        return Directory.EnumerateFileSystemEntries(directory, "*", SearchOption.AllDirectories)
            .Select(entry => (RelativePath(directory, entry), Directory.Exists(entry) ? null : Convert.ToHexString(File.ReadAllBytes(entry))))
            .OrderBy(entry => entry.Item1, StringComparer.Ordinal)
            .ToArray();
    }
}
