using System.Diagnostics;
using Xunit;

namespace Crucible.Core.Tests;

internal static class DotNetProcess
{
    public static ProcessStartInfo CreateStartInfo(DirectoryInfo directory, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = directory.FullName
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return startInfo;
    }

    public static async Task<(int ExitCode, string Stdout, string Stderr)> RunAsync(DirectoryInfo directory, TimeSpan limit, params string[] arguments)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(limit);
        var startInfo = CreateStartInfo(directory, arguments);
        // Generated builds must not leave reusable workers behind or own shared build servers.
        startInfo.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        startInfo.Environment["UseSharedCompilation"] = "false";
        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Unable to start dotnet.");
        try
        {
            var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var stderr = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
            return (process.ExitCode, await stdout, await stderr);
        }
        catch (OperationCanceledException ex) when (!TestContext.Current.CancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"dotnet {string.Join(' ', arguments)} exceeded {limit}.", ex);
        }
        finally
        {
            if (!process.HasExited)
            {
                await StopAsync(process);
            }
        }
    }

    public static async Task StopAsync(Process process)
    {
        if (!process.HasExited)
        {
            process.Kill(entireProcessTree: true);
        }

        // A canceled test still needs a separate budget to reap its child and finish reading both pipes.
        using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await process.WaitForExitAsync(cleanup.Token);
    }
}
