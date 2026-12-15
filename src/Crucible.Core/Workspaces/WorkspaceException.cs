namespace Crucible.Core.Workspaces;

public sealed class WorkspaceException(string code, string location, string reason, string action) : Exception(reason)
{
    public string Code { get; } = code;

    public string Location { get; } = location;

    public string Action { get; } = action;
}
