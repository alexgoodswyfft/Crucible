using System.Text;
using Crucible.Core.Templates;

namespace Crucible.Core.Workspaces;

internal sealed class ServiceCreationArtifacts(string workspace, ServiceCreationOperations operations)
{
    private readonly List<string> _createdParents = [];
    private readonly List<string> _generatedDirectories = [];
    private readonly List<string> _generatedFiles = [];
    private string? _outputRoot;

    public string? CandidatePath { get; private set; }

    public bool Published { get; private set; }

    public bool HasOwnedPaths => this._outputRoot is not null || this.CandidatePath is not null || this._createdParents.Count > 0;

    public void Stage(IEnumerable<string> missingParents, string destination, List<TemplateRenderer.RenderedAsset> assets, CancellationToken cancellationToken)
    {
        foreach (var parent in missingParents)
        {
            cancellationToken.ThrowIfCancellationRequested();
            this.CreateDirectory(parent);
            this._createdParents.Add(parent);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var staging = Path.Combine(Path.GetDirectoryName(destination)!, $".crucible-{Guid.NewGuid():N}");
        this.CreateDirectory(staging);
        this._outputRoot = staging;

        foreach (var asset in assets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            this.EnsureGeneratedDirectory(Path.GetDirectoryName(asset.Path));
            using var output = OpenNewFile(Path.Combine(staging, asset.Path));
            this._generatedFiles.Add(asset.Path);
            operations.Write(output, Encoding.UTF8.GetBytes(asset.Content));
        }
    }

    public void WriteCandidate(ReadOnlyMemory<byte> candidate)
    {
        var path = Path.Combine(workspace, $".crucible-{Guid.NewGuid():N}.tmp");
        _ = WorkspaceDirectory.Resolve(workspace, workspace);
        using var stream = OpenNewFile(path);
        this.CandidatePath = path;
        operations.Write(stream, candidate);
    }

    public void Publish(string destination)
    {
        try
        {
            _ = WorkspaceDirectory.Resolve(this._outputRoot!, workspace);
            Directory.Move(this._outputRoot!, destination);
        }
        catch (IOException) when (ReadAttributes(destination) is not null)
        {
            throw Occupied(destination);
        }

        this._outputRoot = destination;
        this.Published = true;
    }

    public IReadOnlyList<string> Cleanup(bool keepOutput)
    {
        var retained = new List<string>();
        if (this.CandidatePath is { } temporary)
        {
            this.Remove(temporary, directory: false, retained);
        }

        if (!keepOutput && this._outputRoot is { } output)
        {
            foreach (var file in this._generatedFiles)
            {
                this.Remove(Path.Combine(output, file), directory: false, retained);
            }

            for (var index = this._generatedDirectories.Count - 1; index >= 0; index--)
            {
                this.Remove(Path.Combine(output, this._generatedDirectories[index]), directory: true, retained);
            }

            this.Remove(output, directory: true, retained);
        }

        if (!keepOutput)
        {
            for (var index = this._createdParents.Count - 1; index >= 0; index--)
            {
                this.Remove(this._createdParents[index], directory: true, retained);
            }
        }

        return retained;
    }

    public IReadOnlyList<string> GetOwnedRoots()
    {
        var paths = new List<string>(this._createdParents);
        if (this._outputRoot is not null)
        {
            paths.Add(this._outputRoot);
        }

        if (this.CandidatePath is not null && MayExist(this.CandidatePath))
        {
            paths.Add(this.CandidatePath);
        }

        return paths;
    }

    private static FileStream OpenNewFile(string path)
    {
        return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    }

    private void CreateDirectory(string path)
    {
        _ = WorkspaceDirectory.Resolve(Path.GetDirectoryName(path)!, workspace);
        if (ReadAttributes(path) is not null)
        {
            throw Occupied(path);
        }

        _ = Directory.CreateDirectory(path);
    }

    private void EnsureGeneratedDirectory(string? relativePath)
    {
        if (string.IsNullOrEmpty(relativePath) || this._generatedDirectories.Contains(relativePath, StringComparer.Ordinal))
        {
            return;
        }

        this.EnsureGeneratedDirectory(Path.GetDirectoryName(relativePath));
        this.CreateDirectory(Path.Combine(this._outputRoot!, relativePath));
        this._generatedDirectories.Add(relativePath);
    }

    private void Remove(string path, bool directory, List<string> retained)
    {
        try
        {
            _ = WorkspaceDirectory.Resolve(Path.GetDirectoryName(path)!, workspace);
            if (ReadAttributes(path) is not { } attributes)
            {
                return;
            }

            WorkspaceDirectory.RejectLink(path, attributes);
            if (((attributes & FileAttributes.Directory) != 0) != directory)
            {
                retained.Add(path);
                return;
            }

            operations.Delete(path, directory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or WorkspaceException)
        {
            if (MayExist(path))
            {
                retained.Add(path);
            }
        }
    }

    private static bool MayExist(string path)
    {
        try
        {
            return ReadAttributes(path) is not null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    private static FileAttributes? ReadAttributes(string path)
    {
        try
        {
            return File.GetAttributes(path);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    private static WorkspaceException Occupied(string path)
    {
        return new WorkspaceException("CRU-CONFLICT", path, "service destination is occupied", "choose an unused service path.");
    }
}
