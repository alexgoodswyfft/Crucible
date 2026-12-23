namespace Crucible.Core.Workspaces;

public interface ILocalApiPreview
{
    Task<LocalApiPlan> PreviewAsync(string workspace, string service, CancellationToken cancellationToken);
}
