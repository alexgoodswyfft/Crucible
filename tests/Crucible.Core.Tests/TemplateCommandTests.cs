using System.Diagnostics;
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
        var cancellationToken = TestContext.Current.CancellationToken;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));

        var directory = Directory.CreateTempSubdirectory("crucible-discovery-");
        try
        {
            var startInfo = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = directory.FullName
            };

            startInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "crucible-cli", "Crucible.Cli.dll"));
            foreach (var argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Unable to start Crucible.");
            try
            {
                var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
                var stderr = process.StandardError.ReadToEndAsync(timeout.Token);
                await process.WaitForExitAsync(timeout.Token);

                Assert.Empty(directory.EnumerateFileSystemInfos());
                return (process.ExitCode, await stdout, await stderr);
            }
            finally
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    using var cleanupTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                    await process.WaitForExitAsync(cleanupTimeout.Token);
                }
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
