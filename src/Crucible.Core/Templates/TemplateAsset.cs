namespace Crucible.Core.Templates;

public sealed record TemplateAsset(string Name, string OutputPath)
{
    public Stream Open()
    {
        var resourceName = $"Crucible.Core.Templates.AspNetApi.v1.{this.Name}.tmpl";

        return typeof(TemplateAsset).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Missing embedded template asset '{resourceName}'.");
    }
}
