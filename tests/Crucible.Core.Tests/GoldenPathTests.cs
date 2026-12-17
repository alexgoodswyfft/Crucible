using System.Text.Json.Nodes;
using System.Xml.Linq;
using Xunit;

namespace Crucible.Core.Tests;

public sealed class GoldenPathTests(ITestOutputHelper output) : IDisposable
{
    private const string Solution = "Service_catalog_api.slnx";
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("crucible-m1-");

    [Fact]
    public async Task CreatesAndRunsGeneratedApi()
    {
        var workspace = this._root.CreateSubdirectory("workspace");
        var template = await this.InitializeAndDiscoverAsync(workspace);
        await this.CreateAndValidateAsync(workspace, template);

        var service = new DirectoryInfo(Path.Combine(workspace.FullName, "services", "catalog-api"));
        await this.BuildAndTestAsync(service);
        await GeneratedApi.ProbeAsync(service, output);
    }

    public void Dispose()
    {
        this._root.Delete(recursive: true);
        output.WriteLine($"Removed {this._root.FullName}");
    }

    private async Task<string> InitializeAndDiscoverAsync(DirectoryInfo workspace)
    {
        var init = await this.RunCliAsync(workspace, "init");
        Assert.Equal($"Initialized workspace: {workspace.FullName}{Environment.NewLine}", init);
        Assert.Equal("crucible.json", Assert.Single(workspace.EnumerateFileSystemInfos()).Name);

        var empty = WorkspaceFiles.Snapshot(workspace.FullName);
        var catalog = await this.RunCliAsync(workspace, "template", "list");
        Assert.Equal(empty, WorkspaceFiles.Snapshot(workspace.FullName));
        var row = Assert.Single(catalog.Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1));
        Assert.StartsWith("aspnet-api\t1.0.1\tapi\tname\tpath (default: services/<name>)\t", row, StringComparison.Ordinal);
        return row.Split('\t')[0];
    }

    private async Task CreateAndValidateAsync(DirectoryInfo workspace, string template)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var manifest = Path.Combine(workspace.FullName, "crucible.json");

        string[] create = ["service", "create", "catalog-api", "--template", template];
        var created = await this.RunCliAsync(workspace, create);
        Assert.Equal($"Created service: catalog-api (services/catalog-api){Environment.NewLine}", created);
        var original = await File.ReadAllBytesAsync(manifest, cancellationToken);
        const string expected = """{"schemaVersion":1,"services":[{"name":"catalog-api","kind":"api","path":"services/catalog-api"}]}""";
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(original)), "Unexpected service registration.");
        var valid = await this.RunCliAsync(workspace, "validate");
        Assert.Equal($"Valid workspace: {workspace.FullName} (1 services){Environment.NewLine}", valid);
        Assert.Equal(original, await File.ReadAllBytesAsync(manifest, cancellationToken));

        var occupied = workspace.CreateSubdirectory("apps/occupied");
        await File.WriteAllBytesAsync(Path.Combine(occupied.FullName, "keep.bin"), new byte[] { 0, 255, 1 }, cancellationToken);
        await this.AssertRejectedAsync(workspace, "CRU-IDENTITY", create);
        string[] other = ["service", "create", "other", "--template", template];
        await this.AssertRejectedAsync(workspace, "CRU-CONFLICT", [.. other, "--path", "apps/occupied"]);
        await File.WriteAllTextAsync(manifest, "{", cancellationToken);
        await this.AssertRejectedAsync(workspace, "CRU-SYNTAX", "validate");
        await this.AssertRejectedAsync(workspace, "CRU-SYNTAX", other);
        await File.WriteAllBytesAsync(manifest, original, cancellationToken);
        Assert.Equal(valid, await this.RunCliAsync(workspace, "validate"));
    }

    private async Task BuildAndTestAsync(DirectoryInfo service)
    {
        var results = this._root.CreateSubdirectory("results");
        Assert.Equal("10.0.116", (await this.RunSdkAsync(service, "--version")).Trim());
        await this.RunSdkAsync(service, "restore", Solution, "-p:Configuration=Release");
        await this.RunSdkAsync(service, "format", Solution, "--verify-no-changes", "--no-restore");
        await this.RunSdkAsync(service, "build", Solution, "--configuration", "Release", "--no-restore");
        await this.RunSdkAsync(service, "test", "--solution", Solution, "--configuration", "Release", "--no-build",
            "--minimum-expected-tests", "6", "--results-directory", results.FullName, "--report-xunit-trx", "--report-xunit-trx-filename", "Generated.trx");
        this.VerifyGeneratedResults(Path.Combine(results.FullName, "Generated.trx"));
    }

    private async Task<string> RunCliAsync(DirectoryInfo workspace, params string[] arguments)
    {
        var result = await CliProcess.RunAsync(workspace, arguments);
        output.WriteLine($"crucible {string.Join(' ', arguments)} exited {result.ExitCode}: {result.Stdout}{result.Stderr}");
        Assert.Empty(result.Stderr);
        Assert.Equal(0, result.ExitCode);
        return result.Stdout;
    }

    private async Task AssertRejectedAsync(DirectoryInfo workspace, string code, params string[] arguments)
    {
        var before = WorkspaceFiles.Snapshot(workspace.FullName);
        var result = await CliProcess.RunAsync(workspace, arguments);
        output.WriteLine($"crucible {string.Join(' ', arguments)} exited {result.ExitCode}: {result.Stdout}{result.Stderr}");
        Assert.Equal(1, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.StartsWith($"error {code}:", result.Stderr, StringComparison.Ordinal);
        Assert.Equal(before, WorkspaceFiles.Snapshot(workspace.FullName));
    }

    private async Task<string> RunSdkAsync(DirectoryInfo service, params string[] arguments)
    {
        var command = $"dotnet {string.Join(' ', arguments)}";
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        output.WriteLine(command);
        var result = await DotNetProcess.RunAsync(service, TimeSpan.FromMinutes(2), arguments);
        output.WriteLine($"Exit {result.ExitCode} after {elapsed.Elapsed}");
        Assert.True(result.ExitCode == 0, $"{command} exited {result.ExitCode}\n{result.Stdout}\n{result.Stderr}");
        return result.Stdout;
    }

    private void VerifyGeneratedResults(string path)
    {
        var report = XElement.Load(path);
        var ns = report.Name.Namespace;
        var results = report.Element(ns + "Results")!.Elements(ns + "UnitTestResult").ToArray();
        const string prefix = "Crucible.Generated.Service_catalog_api.Tests.GreetingTests.";
        string[] cases =
        [
            "AcceptsMaximumLengthName",
            "GreetsNamedCaller",
            "RejectsMissingOrBlankName(name: \" \")",
            "RejectsMissingOrBlankName(name: \"\")",
            "RejectsMissingOrBlankName(name: null)",
            "RejectsOverlongName"
        ];
        output.WriteLine($"Generated tests: {results.Length}");
        foreach (var result in results)
        {
            var outcome = (string?)result.Attribute("outcome");
            output.WriteLine($"{result.Attribute("testName")?.Value}: {outcome}");
            Assert.Equal("Passed", outcome);
        }

        Assert.Equal(cases.Select(name => prefix + name), results.Select(result => (string?)result.Attribute("testName")).Order(StringComparer.Ordinal));
    }
}
