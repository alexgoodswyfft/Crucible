using System.Text;
using Xunit;

namespace Crucible.Core.Tests;

public sealed class ServiceCommandTests : IDisposable
{
    private const string ExistingManifest = """{"schemaVersion":1,"services":[{"name":"catalog-api","kind":"api","path":"services/catalog-api"}]}""";

    private readonly DirectoryInfo _invocation = Directory.CreateTempSubdirectory("crucible-create-cli-");

    [Fact]
    public async Task CreatesDefaultAndCustomServicesAndAppendsDeclarations()
    {
        var workspace = this._invocation.CreateSubdirectory("workspace with spaces");
        var init = await CliProcess.RunAsync(workspace, "init");
        Assert.Equal(0, init.ExitCode);

        var first = await CliProcess.RunAsync(workspace, "service", "create", "catalog-api", "--template", "aspnet-api");
        AssertCreated(first, "catalog-api", "services/catalog-api");
        var defaultService = Assert.Single(Assert.Single(workspace.GetDirectories("services")).GetDirectories());
        Assert.Equal("catalog-api", defaultService.Name);
        AssertGeneratedFiles(defaultService.FullName, "catalog-api", "Service_catalog_api");

        const string firstManifest = """
            {
              "schemaVersion": 1,
              "services": [
                {
                  "name": "catalog-api",
                  "kind": "api",
                  "path": "services/catalog-api"
                }
              ]
            }
            """ + "\n";
        var manifest = Path.Combine(workspace.FullName, "crucible.json");
        var cancellationToken = TestContext.Current.CancellationToken;
        Assert.Equal(Encoding.UTF8.GetBytes(firstManifest), await File.ReadAllBytesAsync(manifest, cancellationToken));
        var firstServiceSnapshot = Snapshot(defaultService.FullName);

        var second = await CliProcess.RunAsync(
            this._invocation, "service", "create", "a--b", "--template:aspnet-api", "--path=apps/catalog", "--workspace", workspace.Name);
        AssertCreated(second, "a--b", "apps/catalog");
        var customService = Assert.Single(Assert.Single(workspace.GetDirectories("apps")).GetDirectories());
        Assert.Equal("catalog", customService.Name);
        AssertGeneratedFiles(customService.FullName, "a--b", "Service_a__b");
        Assert.Equal(firstServiceSnapshot, Snapshot(defaultService.FullName));

        const string secondManifest = """
            {
              "schemaVersion": 1,
              "services": [
                {
                  "name": "catalog-api",
                  "kind": "api",
                  "path": "services/catalog-api"
                },
                {
                  "name": "a--b",
                  "kind": "api",
                  "path": "apps/catalog"
                }
              ]
            }
            """ + "\n";
        Assert.Equal(Encoding.UTF8.GetBytes(secondManifest), await File.ReadAllBytesAsync(manifest, cancellationToken));
        string[] workspaceEntries = ["apps", "crucible.json", "services"];
        Assert.Equal(workspaceEntries, workspace.EnumerateFileSystemInfos().Select(entry => entry.Name).Order(StringComparer.Ordinal));

        var validate = await CliProcess.RunAsync(this._invocation, "validate", "--workspace", workspace.Name);
        Assert.Equal(0, validate.ExitCode);
        Assert.Equal($"Valid workspace: {workspace.FullName} (2 services){Environment.NewLine}", validate.Stdout);
        Assert.Empty(validate.Stderr);
        Assert.Equal(Encoding.UTF8.GetBytes(secondManifest), await File.ReadAllBytesAsync(manifest, cancellationToken));
    }

    [Theory]
    [InlineData("--help", "service create <name>")]
    [InlineData("service --help", "create <name>")]
    [InlineData("service create -h", "Lowercase portable service name.")]
    [InlineData("service create --help --unknown", "--template <id>")]
    [InlineData("service create --help", "services/<name>")]
    public async Task HelpSucceedsWithoutWorkspaceAccess(string invocation, string description)
    {
        var result = await CliProcess.RunAsync(this._invocation, invocation.Split(' '));

        Assert.Equal(0, result.ExitCode);
        Assert.Contains(description, result.Stdout, StringComparison.Ordinal);
        Assert.Empty(result.Stderr);
        Assert.Empty(this._invocation.EnumerateFileSystemInfos());
    }

    [Theory]
    [InlineData("--help", 0)]
    [InlineData("catalog-api", 2)]
    public async Task CreationUsageShowsTheRequiredTemplateOption(string argument, int exitCode)
    {
        var result = await CliProcess.RunAsync(this._invocation, "service", "create", argument);

        Assert.Equal(exitCode, result.ExitCode);
        var output = exitCode == 0 ? result.Stdout : result.Stderr;
        var synopsis = $"Usage:{Environment.NewLine}  crucible service create <name> --template <id> [options]{Environment.NewLine}";
        Assert.Contains(synopsis, output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("service")]
    [InlineData("service Create")]
    [InlineData("service create")]
    [InlineData("service create catalog-api")]
    [InlineData("service create --template aspnet-api")]
    [InlineData("service create catalog-api --Template aspnet-api")]
    [InlineData("service create catalog-api --template=")]
    [InlineData("service create --unknown --template aspnet-api")]
    [InlineData("service create catalog-api --template aspnet-api extra")]
    [InlineData("service create catalog-api --template aspnet-api --template")]
    [InlineData("service create catalog-api --template aspnet-api --path apps/api --path")]
    [InlineData("service create catalog-api --template aspnet-api --workspace . --workspace")]
    [InlineData("service create catalog-api --template aspnet-api --path")]
    [InlineData("service create catalog-api --template aspnet-api --workspace")]
    public async Task GrammarErrorsWriteUsageAndPreserveWorkspace(string invocation)
    {
        await WriteManifestAsync(this._invocation, """{"schemaVersion":1,"services":[]}""");
        var original = Snapshot(this._invocation.FullName);

        var result = await CliProcess.RunAsync(this._invocation, invocation.Split(' '));

        Assert.Equal(2, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.Contains("Usage:", result.Stderr, StringComparison.Ordinal);
        Assert.Contains("crucible service", result.Stderr, StringComparison.Ordinal);
        Assert.Equal(original, Snapshot(this._invocation.FullName));
    }

    [Fact]
    public async Task AcceptsAnOptionLikeWorkspaceValueAndAnOptionLikeNameAfterTheSeparator()
    {
        var workspace = this._invocation.CreateSubdirectory("--help");
        await WriteManifestAsync(workspace, """{"schemaVersion":1,"services":[]}""");
        var original = Snapshot(this._invocation.FullName);

        var result = await CliProcess.RunAsync(
            this._invocation, "service", "create", "--template", "aspnet-api", "--workspace", "--help", "--", "--help");

        AssertDomainFailure(result, "CRU-IDENTITY", "crucible.json $.services[0].name");
        Assert.Equal(original, Snapshot(this._invocation.FullName));
    }

    [Theory]
    [InlineData("Catalog-api", "aspnet-api", "apps/new", "CRU-IDENTITY", "crucible.json $.services[1].name")]
    [InlineData("com1", "aspnet-api", "apps/new", "CRU-IDENTITY", "crucible.json $.services[1].name")]
    [InlineData("catalog-api", "aspnet-api", "apps/new", "CRU-IDENTITY", "crucible.json $.services[1].name")]
    [InlineData("other", "ASPNet-api", "apps/new", "CRU-TEMPLATE", "--template")]
    [InlineData("other", "aspnet-api", "../outside", "CRU-PATH", "crucible.json $.services[1].path")]
    [InlineData("other", "aspnet-api", "/outside", "CRU-PATH", "crucible.json $.services[1].path")]
    [InlineData("other", "aspnet-api", "apps/nul", "CRU-PATH", "crucible.json $.services[1].path")]
    [InlineData("other", "aspnet-api", "services", "CRU-PATH", "crucible.json $.services[1].path")]
    [InlineData("other", "aspnet-api", "services/catalog-api", "CRU-PATH", "crucible.json $.services[1].path")]
    [InlineData("other", "aspnet-api", "services/catalog-api/nested", "CRU-PATH", "crucible.json $.services[1].path")]
    public async Task RejectsInvalidInputsWithoutChangingRegisteredOrUnrelatedBytes(string name, string template, string path, string code, string location)
    {
        var workspace = this._invocation.CreateSubdirectory("workspace");
        await WriteManifestAsync(workspace, ExistingManifest);
        var existingService = workspace.CreateSubdirectory("services/catalog-api");
        var cancellationToken = TestContext.Current.CancellationToken;
        byte[] existingBytes = [1, 255, 0];
        await File.WriteAllBytesAsync(Path.Combine(existingService.FullName, "existing.bin"), existingBytes, cancellationToken);
        var outside = this._invocation.CreateSubdirectory("outside");
        byte[] outsideBytes = [255, 1, 0];
        await File.WriteAllBytesAsync(Path.Combine(outside.FullName, "keep.bin"), outsideBytes, cancellationToken);
        var original = Snapshot(this._invocation.FullName);

        var result = await CliProcess.RunAsync(workspace, "service", "create", name, "--template", template, "--path", path);

        AssertDomainFailure(result, code, location);
        Assert.Equal(original, Snapshot(this._invocation.FullName));
    }

    [Theory]
    [InlineData(null, "CRU-IO")]
    [InlineData("""{"schemaVersion":1,"services":[""", "CRU-SYNTAX")]
    [InlineData(ExistingManifest, "CRU-IO")]
    public async Task RejectsMissingMalformedOrUnusableWorkspace(string? manifest, string code)
    {
        if (manifest is not null)
        {
            await WriteManifestAsync(this._invocation, manifest);
        }

        byte[] keep = [12, 0, 255];
        await File.WriteAllBytesAsync(Path.Combine(this._invocation.FullName, "keep.bin"), keep, TestContext.Current.CancellationToken);
        var original = Snapshot(this._invocation.FullName);

        var result = await CliProcess.RunAsync(this._invocation, "service", "create", "other", "--template", "aspnet-api");

        AssertDomainFailure(result, code, "crucible.json $");
        Assert.Equal(original, Snapshot(this._invocation.FullName));
    }

    [Theory]
    [InlineData("services/catalog-api", false, "CRU-CONFLICT", "service destination is occupied")]
    [InlineData("services/catalog-api", true, "CRU-CONFLICT", "service destination is occupied")]
    [InlineData("services", false, "CRU-IO", "is not a directory")]
    [InlineData("Services", true, "CRU-PATH", "different casing")]
    [InlineData("services/Catalog-api", true, "CRU-PATH", "different casing")]
    public async Task RejectsUnusableDestinationPathsWithoutChangingTheirContents(string occupiedPath, bool directory, string code, string reason)
    {
        await WriteManifestAsync(this._invocation, """{"schemaVersion":1,"services":[]}""");
        var fullPath = Path.Combine(this._invocation.FullName, occupiedPath);
        var file = directory ? Path.Combine(fullPath, "keep.bin") : fullPath;
        _ = Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        byte[] keep = [18, 255, 255, 0];
        await File.WriteAllBytesAsync(file, keep, TestContext.Current.CancellationToken);
        var original = Snapshot(this._invocation.FullName);

        var result = await CliProcess.RunAsync(this._invocation, "service", "create", "catalog-api", "--template", "aspnet-api");

        AssertDomainFailure(result, code);
        Assert.Contains(reason, result.Stderr, StringComparison.Ordinal);
        Assert.Equal(original, Snapshot(this._invocation.FullName));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RejectsALinkAtTheDestinationOrItsParent(bool parent)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Requires Unix symlink support.");
        var workspace = this._invocation.CreateSubdirectory("workspace");
        var outside = this._invocation.CreateSubdirectory("outside");
        var manifest = """{"schemaVersion":1,"services":[]}""";
        await WriteManifestAsync(workspace, manifest);
        var sentinel = Path.Combine(outside.FullName, "keep.bin");
        byte[] original = [0, 255, 87];
        var cancellationToken = TestContext.Current.CancellationToken;
        await File.WriteAllBytesAsync(sentinel, original, cancellationToken);
        var link = Path.Combine(workspace.FullName, "services");
        if (!parent)
        {
            _ = Directory.CreateDirectory(link);
            link = Path.Combine(link, "catalog-api");
        }

        _ = Directory.CreateSymbolicLink(link, outside.FullName);
        try
        {
            var result = await CliProcess.RunAsync(workspace, "service", "create", "catalog-api", "--template", "aspnet-api");

            AssertDomainFailure(result, "CRU-PATH", "crucible.json $.services[0].path");
            Assert.Equal(outside.FullName, new DirectoryInfo(link).LinkTarget);
            Assert.Equal(Encoding.UTF8.GetBytes(manifest), await File.ReadAllBytesAsync(Path.Combine(workspace.FullName, "crucible.json"), cancellationToken));
            Assert.Equal("keep.bin", Assert.Single(outside.EnumerateFileSystemInfos()).Name);
            Assert.Equal(original, await File.ReadAllBytesAsync(sentinel, cancellationToken));
            string[] workspaceEntries = ["crucible.json", "services"];
            Assert.Equal(workspaceEntries, workspace.EnumerateFileSystemInfos().Select(entry => entry.Name).Order(StringComparer.Ordinal));
        }
        finally
        {
            File.Delete(link);
        }
    }

    public void Dispose()
    {
        this._invocation.Delete(recursive: true);
    }

    private static Task WriteManifestAsync(DirectoryInfo workspace, string manifest)
    {
        return File.WriteAllTextAsync(Path.Combine(workspace.FullName, "crucible.json"), manifest, TestContext.Current.CancellationToken);
    }

    private static string RelativePath(string directory, string path)
    {
        return Path.GetRelativePath(directory, path).Replace(Path.DirectorySeparatorChar, '/');
    }

    private static (string Path, string? Bytes)[] Snapshot(string directory)
    {
        return Directory.EnumerateFileSystemEntries(directory, "*", SearchOption.AllDirectories)
            .Select(entry => (RelativePath(directory, entry), Directory.Exists(entry) ? null : Convert.ToHexString(File.ReadAllBytes(entry))))
            .OrderBy(entry => entry.Item1, StringComparer.Ordinal)
            .ToArray();
    }

    private static void AssertGeneratedFiles(string directory, string name, string stem)
    {
        var appProject = $"src/{stem}.Api/{stem}.Api.csproj";
        var testProject = $"tests/{stem}.Api.Tests/{stem}.Api.Tests.csproj";
        string[] expected =
        [
            ".editorconfig", ".gitattributes", "Directory.Build.props", "Directory.Packages.props", "NuGet.Config",
            "README.md", $"{stem}.slnx", "global.json", $"src/{stem}.Api/Greeting.cs", $"src/{stem}.Api/Program.cs",
            appProject, $"tests/{stem}.Api.Tests/GreetingTests.cs", testProject
        ];
        var actual = Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            .Select(file => RelativePath(directory, file))
            .Order(StringComparer.Ordinal);
        Assert.Equal(expected, actual);

        var solution = File.ReadAllText(Path.Combine(directory, $"{stem}.slnx"));
        Assert.Contains($"<Project Path=\"{appProject}\"", solution, StringComparison.Ordinal);
        Assert.Contains($"<Project Path=\"{testProject}\"", solution, StringComparison.Ordinal);
        var tests = File.ReadAllText(Path.Combine(directory, testProject));
        Assert.Contains($"<RootNamespace>Crucible.Generated.{stem}.Tests</RootNamespace>", tests, StringComparison.Ordinal);
        Assert.Contains($"<ProjectReference Include=\"../../{appProject}\"", tests, StringComparison.Ordinal);
        var app = File.ReadAllText(Path.Combine(directory, appProject));
        Assert.Contains($"<RootNamespace>Crucible.Generated.{stem}</RootNamespace>", app, StringComparison.Ordinal);
        var readme = File.ReadAllText(Path.Combine(directory, "README.md"));
        Assert.StartsWith($"# {name}\n", readme, StringComparison.Ordinal);
        Assert.Contains($"dotnet restore {stem}.slnx -p:Configuration=Release", readme, StringComparison.Ordinal);
    }

    private static void AssertCreated((int ExitCode, string Stdout, string Stderr) result, string name, string path)
    {
        Assert.Equal(0, result.ExitCode);
        Assert.Equal($"Created service: {name} ({path}){Environment.NewLine}", result.Stdout);
        Assert.Empty(result.Stderr);
    }

    private static void AssertDomainFailure((int ExitCode, string Stdout, string Stderr) result, string code, string location = "")
    {
        Assert.Equal(1, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.StartsWith($"error {code}: {location}", result.Stderr, StringComparison.Ordinal);
        Assert.Contains("; ", Assert.Single(result.Stderr.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)), StringComparison.Ordinal);
    }
}
