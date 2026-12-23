using Pulumi.Automation;

namespace Crucible.Infrastructure;

internal sealed class PreviewActions
{
    public const string ImageName = "api-image";
    public const string ContainerName = "api-container";

    private readonly Dictionary<string, OperationType> _operations = new(StringComparer.Ordinal);

    public string ImageAction => this.GetAction(ImageName);

    public string ContainerAction => this.GetAction(ContainerName);

    public void Observe(string type, string urn, OperationType operation)
    {
        var name = type switch
        {
            "docker:index/image:Image" => ImageName,
            "docker:index/container:Container" => ContainerName,
            _ => null
        };
        if (name is not null && urn.EndsWith($"::{name}", StringComparison.Ordinal))
        {
            this._operations.Add(name, operation);
        }
    }

    private string GetAction(string name)
    {
        if (!this._operations.TryGetValue(name, out var operation) || operation != OperationType.Create)
        {
            throw new LocalStackException("Pulumi did not report the expected fresh image and container actions. Inspect the local stack before retrying.");
        }

        return operation.ToString().ToLowerInvariant();
    }
}
