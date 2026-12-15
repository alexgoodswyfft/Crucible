using System.Text;
using Crucible.Core.Templates;
using Crucible.Core.Workspaces;
using Xunit;

namespace Crucible.Core.Tests;

public sealed class TemplateRendererTests
{
    [Theory]
    [InlineData("{{Unknown}}\n")]
    [InlineData("{{ServiceName}\n")]
    [InlineData("\uFEFFcontent\n")]
    [InlineData("content\r\n")]
    [InlineData("content")]
    public void RejectsInvalidAssetText(string content)
    {
        var source = Encoding.UTF8.GetBytes(content);
        AssertInvalid([new("asset", "README.md")], _ => new MemoryStream(source));
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("/rooted")]
    [InlineData(@"src\outside")]
    [InlineData("src/NUL.txt")]
    [InlineData("src/file.")]
    [InlineData("src//file")]
    public void RejectsInvalidAssetPaths(string path)
    {
        AssertInvalid([new("asset", path)], _ => new MemoryStream("content\n"u8.ToArray()));
    }

    [Theory]
    [InlineData("src/Service_example.cs", "src/{{ServiceStem}}.cs")]
    [InlineData("src/FILE.cs", "src/file.cs")]
    [InlineData("src/first.cs", "SRC/second.cs")]
    [InlineData("src/file", "src/file/nested")]
    [InlineData("src/file/nested", "src/file")]
    public void RejectsCollidingRenderedPaths(string first, string second)
    {
        AssertInvalid([new("first", first), new("second", second)], _ => new MemoryStream("content\n"u8.ToArray()));
    }

    [Fact]
    public void RejectsOversizedAndMalformedAssets()
    {
        AssertInvalid([new("large", "large.txt")], _ => new MemoryStream(new byte[65_537]));
        AssertInvalid([new("invalid", "invalid.txt")], _ => new MemoryStream([255, (byte)'\n']));
    }

    private static void AssertInvalid(TemplateAsset[] assets, Func<TemplateAsset, Stream> openAsset)
    {
        var template = TemplateCatalog.BuiltIn[0] with { Assets = [.. assets] };
        var exception = Assert.Throws<WorkspaceException>(() => TemplateRenderer.Render(template, "example", openAsset, TestContext.Current.CancellationToken));
        Assert.Equal("CRU-INTERNAL", exception.Code);
        Assert.Contains("aspnet-api asset", exception.Location, StringComparison.Ordinal);
    }
}
