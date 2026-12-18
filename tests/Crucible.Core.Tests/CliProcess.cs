namespace Crucible.Core.Tests;

internal static class CliProcess
{
    public static Task<(int ExitCode, string Stdout, string Stderr)> RunAsync(DirectoryInfo directory, params string[] arguments)
    {
        var cli = Path.Combine(AppContext.BaseDirectory, "crucible-cli", "Crucible.Cli.dll");
        return DotNetProcess.RunAsync(directory, TimeSpan.FromSeconds(20), [cli, .. arguments]);
    }
}
