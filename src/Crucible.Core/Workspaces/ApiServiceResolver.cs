using Crucible.Core.Templates;

namespace Crucible.Core.Workspaces;

public static class ApiServiceResolver
{
    private static readonly EnumerationOptions ExactSpelling = new()
    {
        AttributesToSkip = 0,
        IgnoreInaccessible = false,
        MatchCasing = MatchCasing.CaseSensitive
    };

    public static (string WorkspacePath, string Name, string ServicePath, string ProjectPath) Resolve(
        string name, string? directory, string invocationDirectory, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var workspace = WorkspaceDirectory.Resolve(directory, invocationDirectory);
        var services = WorkspaceValidator.ReadValidatedServices(workspace, WorkspaceManifestFile.Read(workspace), cancellationToken);
        var index = FindService(services, name);
        var service = services[index];
        var serviceDirectory = Path.GetFullPath(service.Path, workspace);
        var projectPath = TemplateRenderer.GetApiProjectPath(service.Name);
        var location = $"{WorkspaceDirectory.ManifestLocation(WorkspaceValidator.ServiceField(index, "path"))} ({projectPath})";
        return (workspace, service.Name, serviceDirectory, VerifyProject(serviceDirectory, projectPath, location, cancellationToken));
    }

    public static string ResolveIdentity(string name, string? directory, string invocationDirectory, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var workspace = WorkspaceDirectory.Resolve(directory, invocationDirectory);
        var services = WorkspaceValidator.ReadServices(WorkspaceManifestFile.Read(workspace));
        WorkspaceValidator.ValidateDeclarations(workspace, services, new ServicePath.Declarations());
        FindService(services, name);
        return workspace;
    }

    private static int FindService(WorkspaceValidator.Service[] services, string name)
    {
        var index = Array.FindIndex(services, service => string.Equals(service.Name, name, StringComparison.Ordinal));
        return index >= 0 ? index
            : throw new WorkspaceException("CRU-IDENTITY", WorkspaceDirectory.ManifestLocation("$.services"),
                "service name is not declared in this workspace", "use the exact name of a registered API.");
    }

    private static string VerifyProject(string directory, string projectPath, string location, CancellationToken cancellationToken)
    {
        var components = projectPath.Split('/');
        for (var index = 0; index < components.Length; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var component = components[index];
            try
            {
                var entry = Directory.EnumerateFileSystemEntries(directory, component, ExactSpelling).FirstOrDefault()
                    ?? throw new WorkspaceException("CRU-IO", location, $"project path component \"{component}\" was not found with the expected spelling",
                        "restore the expected API project layout.");
                var attributes = File.GetAttributes(entry);
                WorkspaceDirectory.RejectLink(entry, attributes, location);
                var isDirectory = (attributes & FileAttributes.Directory) != 0;
                if (isDirectory != (index < components.Length - 1))
                {
                    throw new WorkspaceException("CRU-IO", location, $"project path component \"{component}\" has the wrong entry type",
                        "restore the expected API project layout.");
                }

                directory = entry;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new WorkspaceException("CRU-IO", location, $"cannot inspect project path component \"{component}\"",
                    "check that the project exists and its path is accessible.");
            }
        }

        return directory;
    }
}
