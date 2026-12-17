using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Xunit;

namespace Crucible.Core.Tests;

internal static class GeneratedApi
{
    public static async Task ProbeAsync(DirectoryInfo service, ITestOutputHelper output)
    {
        const string assembly = "src/Service_catalog_api.Api/bin/Release/net10.0/Service_catalog_api.Api.dll";
        const string url = "http://127.0.0.1:0";
        var startInfo = DotNetProcess.CreateStartInfo(service, assembly, "--urls", url);
        // Ambient Kestrel endpoints can override --urls. Keep only host and OS paths.
        startInfo.Environment.Clear();
        string[] paths = ["PATH", "DOTNET_ROOT", "SystemRoot", "HOME", "USERPROFILE", "TEMP", "TMP", "TMPDIR"];
        foreach (var key in paths)
        {
            if (Environment.GetEnvironmentVariable(key) is { } value)
            {
                startInfo.Environment[key] = value;
            }
        }

        startInfo.Environment["Logging__Console__FormatterOptions__ColorBehavior"] = "Disabled";

        var listening = new TaskCompletionSource<Uri?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var stdout = new StringBuilder();
        var stderr = new StringBuilder();
        using var process = new Process { StartInfo = startInfo };
        process.OutputDataReceived += (_, args) =>
        {
            if (args.Data is null)
            {
                listening.TrySetResult(null);
                return;
            }

            Capture(stdout, args.Data);
            const string marker = "Now listening on: ";
            var line = args.Data.TrimStart();
            if (line.StartsWith(marker, StringComparison.Ordinal)
                && Uri.TryCreate(line[marker.Length..], UriKind.Absolute, out var address)
                && address.Scheme == Uri.UriSchemeHttp && address.Host == "127.0.0.1" && address.Port > 0)
            {
                listening.TrySetResult(address);
            }
        };
        process.ErrorDataReceived += (_, args) => Capture(stderr, args.Data);

        var elapsed = Stopwatch.StartNew();
        output.WriteLine($"dotnet {assembly} --urls {url}");
        process.Start();
        try
        {
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            output.WriteLine($"API PID {process.Id}");
            output.WriteLine("Waiting up to 20 seconds for the API to announce its loopback address.");
            var address = await listening.Task.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken)
                ?? throw new InvalidOperationException("Generated API stopped before reporting a loopback address.");
            using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
            {
                BaseAddress = address,
                Timeout = TimeSpan.FromSeconds(5)
            };
            await CheckAsync(client, "/greet?name=Ada", HttpStatusCode.OK, """{"message":"Hello, Ada!"}""", output);
            await CheckAsync(client, "/greet", HttpStatusCode.BadRequest, """{"error":"name must contain 1-80 characters"}""", output);
            Assert.False(process.HasExited, "Generated API exited unexpectedly.");
        }
        catch (Exception ex)
        {
            output.WriteLine($"API probe failed after {elapsed.Elapsed}: {ex.Message}");
            throw;
        }
        finally
        {
            await DotNetProcess.StopAsync(process);
            output.WriteLine($"API exited {process.ExitCode} after {elapsed.Elapsed}. stdout:\n{stdout}\nstderr:\n{stderr}");
        }
    }

    private static void Capture(StringBuilder log, string? line)
    {
        const int limit = 8192;
        if (line is not null && log.Length < limit)
        {
            log.Append(line, 0, Math.Min(line.Length, limit - log.Length)).AppendLine();
        }
    }

    private static async Task CheckAsync(HttpClient client, string path, HttpStatusCode status, string expected, ITestOutputHelper output)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        output.WriteLine($"GET {path}");
        using var response = await client.GetAsync(path, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        output.WriteLine($"{(int)response.StatusCode} {body}");
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(body)), $"Expected {expected}, got {body}.");
    }
}
