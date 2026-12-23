using Xunit;

namespace Crucible.Core.Tests;

public sealed class PreviewCommandTests : IDisposable
{
    private readonly DirectoryInfo _invocation = Directory.CreateTempSubdirectory("crucible-preview-cli-");

    [Theory]
    [InlineData("-h")]
    [InlineData("--help")]
    public async Task ExplainsTheCommandWithoutAWorkspace(string option)
    {
        var (exitCode, stdout, stderr) = await CliProcess.RunAsync(this._invocation, "preview", option);

        Assert.Equal(0, exitCode);
        Assert.Contains("crucible preview <name>", stdout, StringComparison.Ordinal);
        Assert.Contains("--workspace <directory>", stdout, StringComparison.Ordinal);
        Assert.Empty(stderr);
        Assert.Empty(this._invocation.EnumerateFileSystemInfos());
    }

    [Theory]
    [InlineData("")]
    [InlineData("--unknown")]
    [InlineData("catalog-api other")]
    [InlineData("catalog-api --workspace")]
    [InlineData("catalog-api --workspace one --workspace=two")]
    [InlineData("catalog-api --unknown one")]
    public async Task RejectsInvalidArgumentsBeforeLookingForAWorkspace(string input)
    {
        var (exitCode, stdout, stderr) = await CliProcess.RunAsync(this._invocation,
            ["preview", .. input.Split(' ', StringSplitOptions.RemoveEmptyEntries)]);

        Assert.Equal(2, exitCode);
        Assert.Empty(stdout);
        Assert.Contains("Usage:", stderr, StringComparison.Ordinal);
        Assert.Empty(this._invocation.EnumerateFileSystemInfos());
    }

    [Fact]
    public async Task ReportsAnUnknownExactNameInTheSelectedWorkspace()
    {
        var selected = this._invocation.CreateSubdirectory("selected workspace");
        Assert.Equal(0, (await CliProcess.RunAsync(selected, "init")).ExitCode);
        Assert.Equal(0, (await CliProcess.RunAsync(selected, "service", "create", "catalog-api", "--template", "aspnet-api")).ExitCode);
        var manifest = Path.Combine(selected.FullName, "crucible.json");
        var original = await File.ReadAllBytesAsync(manifest, TestContext.Current.CancellationToken);

        var (exitCode, stdout, stderr) = await CliProcess.RunAsync(this._invocation,
            "preview", "Catalog-api", "--workspace", selected.Name);

        Assert.Equal(1, exitCode);
        Assert.Empty(stdout);
        Assert.Contains("CRU-IDENTITY", stderr, StringComparison.Ordinal);
        Assert.Contains("use the exact name", stderr, StringComparison.Ordinal);
        Assert.Equal(original, await File.ReadAllBytesAsync(manifest, TestContext.Current.CancellationToken));
    }

    public void Dispose() => this._invocation.Delete(recursive: true);
}
