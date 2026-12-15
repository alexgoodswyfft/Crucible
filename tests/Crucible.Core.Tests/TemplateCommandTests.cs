using Xunit;

namespace Crucible.Core.Tests;

public sealed class TemplateCommandTests
{
    [Fact]
    public async Task ListsTheBuiltInTemplateWithoutAWorkspace()
    {
        const string catalog =
            "ID\tVERSION\tKIND\tREQUIRED INPUTS\tOPTIONAL INPUTS\tDESCRIPTION\n" +
            "aspnet-api\t1.0.0\tapi\tname\tpath (default: services/<name>)\tMinimal ASP.NET Core API with greeting validation and xUnit v3/MTP tests.\n";

        var result = await RunCliAsync("template", "list");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(catalog, result.Stdout);
        Assert.Empty(result.Stderr);
    }

    [Theory]
    [InlineData("template --help", "crucible template", "List built-in templates.")]
    [InlineData("template list -h", "crucible template list", "-h, --help")]
    [InlineData("template list --help --unknown", "crucible template list", "-h, --help")]
    public async Task WritesHelpToStdout(string invocation, string usage, string description)
    {
        var result = await RunCliAsync(invocation.Split(' '));

        Assert.Equal(0, result.ExitCode);
        Assert.Contains(usage, result.Stdout, StringComparison.Ordinal);
        Assert.Contains(description, result.Stdout, StringComparison.Ordinal);
        Assert.Empty(result.Stderr);
    }

    [Theory]
    [InlineData("template", "crucible template")]
    [InlineData("template detail", "crucible template")]
    [InlineData("template List", "crucible template")]
    [InlineData("template list extra", "crucible template list")]
    [InlineData("template list --workspace .", "crucible template list")]
    [InlineData("template list -?", "crucible template list")]
    [InlineData("[parse] template list", "crucible <command> [options]")]
    public async Task WritesGrammarErrorsAndUsageToStderr(string invocation, string usage)
    {
        var result = await RunCliAsync(invocation.Split(' '));

        Assert.Equal(2, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.Contains("Usage:", result.Stderr, StringComparison.Ordinal);
        Assert.Contains(usage, result.Stderr, StringComparison.Ordinal);
    }

    private static async Task<(int ExitCode, string Stdout, string Stderr)> RunCliAsync(params string[] arguments)
    {
        var directory = Directory.CreateTempSubdirectory("crucible-discovery-");
        try
        {
            var result = await CliProcess.RunAsync(directory, arguments);
            Assert.Empty(directory.EnumerateFileSystemInfos());
            return result;
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
