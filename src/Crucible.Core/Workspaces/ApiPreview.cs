namespace Crucible.Core.Workspaces;

public static class ApiPreview
{
    public static async Task<(string Workspace, string Service, LocalApiPlan Plan)> RunAsync(
        ILocalApiPreview preview, string name, string? directory, string invocationDirectory, CancellationToken cancellationToken)
    {
        var target = ApiServiceResolver.Resolve(name, directory, invocationDirectory, cancellationToken);
        var plan = await preview.PreviewAsync(target.WorkspacePath, target.Name, cancellationToken).ConfigureAwait(false);
        return (target.WorkspacePath, target.Name, plan);
    }
}
