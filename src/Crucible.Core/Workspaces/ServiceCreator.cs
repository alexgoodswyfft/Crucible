using Crucible.Core.Templates;

namespace Crucible.Core.Workspaces;

public static class ServiceCreator
{
    public static (string Path, IReadOnlyList<string> RetainedPaths) Create(
        string name, string templateId, string? path, string? directory, string invocationDirectory, CancellationToken cancellationToken = default)
    {
        return Create(name, templateId, path, directory, invocationDirectory, new ServiceCreationOperations(), cancellationToken);
    }

    internal static (string Path, IReadOnlyList<string> RetainedPaths) Create(
        string name, string templateId, string? path, string? directory, string invocationDirectory, ServiceCreationOperations operations, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var workspace = WorkspaceDirectory.Resolve(directory, invocationDirectory);
        var original = WorkspaceManifestFile.Read(workspace);
        var existing = WorkspaceValidator.ReadServices(original);
        var existingDeclarations = new ServicePath.Declarations();
        var existingPaths = WorkspaceValidator.ValidateDeclarations(workspace, existing, existingDeclarations);
        WorkspaceValidator.VerifyDirectories(workspace, existingPaths, existingDeclarations, cancellationToken);

        var template = TemplateCatalog.Find(templateId)
            ?? throw new WorkspaceException("CRU-TEMPLATE", "--template", "unknown template ID", "use crucible template list to list available IDs.");
        var relativePath = path ?? template.DefaultPath.Replace("<name>", name, StringComparison.Ordinal);
        WorkspaceValidator.Service[] services = [.. existing, new(name, relativePath)];
        var field = WorkspaceValidator.ServiceField(existing.Length, "path");

        var declarations = new ServicePath.Declarations();
        var paths = WorkspaceValidator.ValidateDeclarations(workspace, services, declarations);
        var (destination, missingParents) = declarations.FindCreationDestination(paths[^1], workspace, field);

        var candidate = WorkspaceManifestJson.Serialize(services);
        var freshDeclarations = new ServicePath.Declarations();
        var candidatePaths = WorkspaceValidator.ValidateDeclarations(workspace, WorkspaceValidator.ReadServices(candidate), freshDeclarations);
        var assets = TemplateRenderer.Render(template, name, operations.OpenAsset, cancellationToken);

        // Publishing can lengthen the paths that were writable under the staging directory.
        var location = WorkspaceDirectory.ManifestLocation(field);
        foreach (var asset in assets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ServicePath.VerifyAbsent(Path.Combine(destination, asset.Path), location);
        }

        var artifacts = new ServiceCreationArtifacts(workspace, operations);
        var manifest = Path.Combine(workspace, WorkspaceDirectory.ManifestName);
        try
        {
            artifacts.Stage(missingParents, destination, assets, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            artifacts.WriteCandidate(candidate);
            cancellationToken.ThrowIfCancellationRequested();

            _ = WorkspaceDirectory.Resolve(workspace, invocationDirectory);
            if (!WorkspaceManifestFile.Read(workspace).Span.SequenceEqual(original.Span))
            {
                throw new WorkspaceException("CRU-CONFLICT", manifest, "manifest changed during service creation", "inspect the workspace before retrying.");
            }

            WorkspaceValidator.VerifyDirectories(workspace, candidatePaths.AsSpan(0, existing.Length), freshDeclarations, cancellationToken);
            var refreshedDestination = freshDeclarations.FindCreationDestination(candidatePaths[^1], workspace, field);
            if (refreshedDestination.MissingParents.Any())
            {
                throw new WorkspaceException("CRU-CONFLICT", destination, "destination parents changed during service creation", "inspect the workspace before retrying.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            artifacts.Publish(destination);
            cancellationToken.ThrowIfCancellationRequested();
            operations.ReplaceManifest(artifacts.CandidatePath!, manifest);
        }
        catch (Exception failure)
        {
            if (artifacts.HasOwnedPaths)
            {
                var readback = ReadBack(workspace);
                if (artifacts.Published && readback is { } afterReplace && afterReplace.Span.SequenceEqual(candidate))
                {
                    return (relativePath, artifacts.Cleanup(keepOutput: true));
                }

                if (readback is not { } current || !current.Span.SequenceEqual(original.Span))
                {
                    var retained = artifacts.GetOwnedRoots();
                    var code = failure is WorkspaceException { Code: "CRU-CONFLICT" } ? "CRU-CONFLICT" : "CRU-IO";
                    throw new WorkspaceException(code, manifest, "registration outcome is indeterminate", RetainedPathsAction(retained));
                }
            }

            var remaining = artifacts.Cleanup(keepOutput: false);
            var error = failure switch
            {
                WorkspaceException domain => domain,
                OperationCanceledException => new WorkspaceException("CRU-CANCELLED", destination, "service creation cancelled before registration", "retry when ready."),
                IOException or UnauthorizedAccessException => new WorkspaceException("CRU-IO", destination, "could not write or register the service", "check workspace write access before retrying."),
                _ => new WorkspaceException("CRU-INTERNAL", destination, "unexpected service creation failure", "report the issue if it persists.")
            };
            if (remaining.Count == 0)
            {
                throw error;
            }

            throw new WorkspaceException(error.Code, error.Location, error.Message, RetainedPathsAction(remaining));
        }

        return (relativePath, artifacts.Cleanup(keepOutput: true));
    }

    private static ReadOnlyMemory<byte>? ReadBack(string workspace)
    {
        try
        {
            _ = WorkspaceDirectory.Resolve(workspace, workspace);
            return WorkspaceManifestFile.Read(workspace);
        }
        catch (WorkspaceException)
        {
            return null;
        }
    }

    private static string RetainedPathsAction(IReadOnlyList<string> paths)
    {
        return paths.Count == 0
            ? "inspect the workspace before retrying."
            : $"inspect retained paths before retrying: {string.Join(", ", paths)}.";
    }
}

internal sealed class ServiceCreationOperations
{
    public Func<TemplateAsset, Stream> OpenAsset { get; init; } = asset => asset.Open();

    public Action<Stream, ReadOnlyMemory<byte>> Write { get; init; } = (stream, bytes) => stream.Write(bytes.Span);

    public Action<string, string> ReplaceManifest { get; init; } = (source, destination) => File.Replace(source, destination, destinationBackupFileName: null);

    public Action<string, bool> Delete { get; init; } = (path, directory) =>
    {
        if (directory)
        {
            Directory.Delete(path);
        }
        else
        {
            File.Delete(path);
        }
    };
}
