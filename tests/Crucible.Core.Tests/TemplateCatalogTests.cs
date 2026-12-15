using System.Text;
using Crucible.Core.Templates;
using Xunit;

namespace Crucible.Core.Tests;

public sealed class TemplateCatalogTests
{
    [Fact]
    public void CatalogIdResolvesToTheCompleteEmbeddedTemplate()
    {
        var listed = Assert.Single(TemplateCatalog.BuiltIn);
        var template = Assert.IsType<TemplateDescriptor>(TemplateCatalog.Find("aspnet-api"));
        Assert.Same(listed, template);
        Assert.Null(TemplateCatalog.Find("ASPNET-API"));
        Assert.Null(TemplateCatalog.Find("unknown"));

        var sourceByOutputPath = template.Assets.ToDictionary(
            asset => asset.OutputPath,
            asset =>
            {
                using var resource = asset.Open();
                using var reader = new StreamReader(resource, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: false);
                var content = reader.ReadToEnd();
                Assert.NotEmpty(content);
                Assert.False(content.StartsWith('\uFEFF'));
                Assert.DoesNotContain('\r', content);
                Assert.EndsWith("\n", content, StringComparison.Ordinal);
                return content;
            },
            StringComparer.Ordinal);

        string[] expectedPaths =
        [
            "{{ServiceStem}}.slnx",
            "README.md",
            ".editorconfig",
            ".gitattributes",
            "global.json",
            "Directory.Build.props",
            "Directory.Packages.props",
            "NuGet.Config",
            "src/{{ServiceStem}}.Api/{{ServiceStem}}.Api.csproj",
            "src/{{ServiceStem}}.Api/Program.cs",
            "src/{{ServiceStem}}.Api/Greeting.cs",
            "tests/{{ServiceStem}}.Api.Tests/{{ServiceStem}}.Api.Tests.csproj",
            "tests/{{ServiceStem}}.Api.Tests/GreetingTests.cs"
        ];
        Assert.Equal(expectedPaths.Order(StringComparer.Ordinal), sourceByOutputPath.Keys.Order(StringComparer.Ordinal));
        Assert.Contains("src/{{ServiceStem}}.Api/{{ServiceStem}}.Api.csproj", sourceByOutputPath["{{ServiceStem}}.slnx"], StringComparison.Ordinal);
        Assert.Contains("tests/{{ServiceStem}}.Api.Tests/{{ServiceStem}}.Api.Tests.csproj", sourceByOutputPath["{{ServiceStem}}.slnx"], StringComparison.Ordinal);
        Assert.Contains("app.MapGet(\"/greet\", Greeting.Create)", sourceByOutputPath["src/{{ServiceStem}}.Api/Program.cs"], StringComparison.Ordinal);
        Assert.Contains("Greeting.Create(\"Ada\")", sourceByOutputPath["tests/{{ServiceStem}}.Api.Tests/GreetingTests.cs"], StringComparison.Ordinal);
    }
}
