using Crucible.Core.Workspaces;
using Xunit;

namespace Crucible.Core.Tests;

public sealed class ApiServiceResolverTests : IDisposable
{
    private const string ApiManifest = """{"schemaVersion":1,"services":[{"name":"catalog-api","kind":"api","path":"services/catalog-api"}]}""";
    private const string ApiDirectory = "services/catalog-api";
    private const string ProjectDirectory = "src/Service_catalog_api.Api";
    private const string ProjectFile = "Service_catalog_api.Api.csproj";

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("crucible-resolve-api-");

    [Fact]
    public async Task ResolvesGeneratedProjectsByExactNameRegardlessOfDeclarationOrder()
    {
        var workspace = this._root.CreateSubdirectory("workspace with spaces");
        Assert.Equal(0, (await CliProcess.RunAsync(workspace, "init")).ExitCode);
        var created = await CliProcess.RunAsync(workspace, "service", "create", "catalog-api", "--template", "aspnet-api");
        Assert.Equal(0, created.ExitCode);
        Assert.Empty(created.Stderr);

        var catalog = Path.Combine(workspace.FullName, "services", "catalog-api");
        var catalogProject = Path.Combine(catalog, "src", "Service_catalog_api.Api", "Service_catalog_api.Api.csproj");
        Assert.True(File.Exists(catalogProject));
        var single = WorkspaceFiles.Snapshot(workspace.FullName);
        var cancellationToken = TestContext.Current.CancellationToken;
        Assert.Equal((workspace.FullName, "catalog-api", catalog, catalogProject),
            ApiServiceResolver.Resolve("catalog-api", null, workspace.FullName, cancellationToken));
        var missingManifest = Assert.Throws<WorkspaceException>(() => ApiServiceResolver.Resolve("catalog-api", null, catalog, cancellationToken));
        Assert.Equal("CRU-IO", missingManifest.Code);
        Assert.Equal("crucible.json $", missingManifest.Location);
        Assert.Equal(single, WorkspaceFiles.Snapshot(workspace.FullName));

        created = await CliProcess.RunAsync(workspace, "service", "create", "a--b", "--template", "aspnet-api", "--path", "apps/custom");
        Assert.Equal(0, created.ExitCode);
        Assert.Empty(created.Stderr);
        var custom = Path.Combine(workspace.FullName, "apps", "custom");
        var customProject = Path.Combine(custom, "src", "Service_a__b.Api", "Service_a__b.Api.csproj");
        Assert.True(File.Exists(customProject));

        var originalOrder = WorkspaceFiles.Snapshot(workspace.FullName);
        Assert.Equal((workspace.FullName, "catalog-api", catalog, catalogProject),
            ApiServiceResolver.Resolve("catalog-api", workspace.Name, this._root.FullName, cancellationToken));
        Assert.Equal((workspace.FullName, "a--b", custom, customProject),
            ApiServiceResolver.Resolve("a--b", workspace.Name, this._root.FullName, cancellationToken));
        Assert.Equal(originalOrder, WorkspaceFiles.Snapshot(workspace.FullName));

        const string reversed = """
            {"schemaVersion":1,"services":[{"name":"a--b","kind":"api","path":"apps/custom"},{"name":"catalog-api","kind":"api","path":"services/catalog-api"}]}
            """;
        await File.WriteAllTextAsync(Path.Combine(workspace.FullName, "crucible.json"), reversed, cancellationToken);
        var reversedOrder = WorkspaceFiles.Snapshot(workspace.FullName);
        Assert.Equal((workspace.FullName, "catalog-api", catalog, catalogProject),
            ApiServiceResolver.Resolve("catalog-api", null, workspace.FullName, cancellationToken));
        Assert.Equal((workspace.FullName, "a--b", custom, customProject),
            ApiServiceResolver.Resolve("a--b", null, workspace.FullName, cancellationToken));
        Assert.Equal(reversedOrder, WorkspaceFiles.Snapshot(workspace.FullName));
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("Catalog-api")]
    [InlineData("catalog")]
    public async Task RejectsNamesThatDoNotExactlyMatch(string name)
    {
        var service = await this.CreateServiceDirectoryAsync(ApiManifest);
        var project = service.CreateSubdirectory(ProjectDirectory);
        await File.WriteAllTextAsync(Path.Combine(project.FullName, ProjectFile), "<Project />", TestContext.Current.CancellationToken);
        var before = WorkspaceFiles.Snapshot(this._root.FullName);

        var failure = Assert.Throws<WorkspaceException>(() => ApiServiceResolver.Resolve(name, null, this._root.FullName, TestContext.Current.CancellationToken));

        Assert.Equal("CRU-IDENTITY", failure.Code);
        Assert.Equal("crucible.json $.services", failure.Location);
        Assert.Contains("exact name", failure.Action, StringComparison.Ordinal);
        Assert.Equal(before, WorkspaceFiles.Snapshot(this._root.FullName));
    }

    [Theory]
    [InlineData("""{"schemaVersion":1,"services":[""", "CRU-SYNTAX", "crucible.json $")]
    [InlineData("""{"schemaVersion":2,"services":[]}""", "CRU-VERSION", "crucible.json $.schemaVersion")]
    [InlineData("""{"schemaVersion":1,"services":[],"provider":"docker"}""", "CRU-SCHEMA", "crucible.json $.provider")]
    [InlineData("""{"schemaVersion":1,"services":[{"name":"catalog-api","kind":"api","path":"services/catalog-api"},{"name":"other","kind":"api","path":"../outside"}]}""",
        "CRU-PATH", "crucible.json $.services[1].path")]
    [InlineData("""{"schemaVersion":1,"services":[{"name":"catalog-api","kind":"api","path":"services/catalog-api"},{"name":"other","kind":"api","path":"services/absent"}]}""",
        "CRU-IO", "crucible.json $.services[1].path")]
    public async Task RejectsAnInvalidWorkspaceBeforeResolvingTheProject(string manifest, string code, string location)
    {
        _ = await this.CreateServiceDirectoryAsync(manifest);
        var before = WorkspaceFiles.Snapshot(this._root.FullName);

        var failure = Assert.Throws<WorkspaceException>(() => ApiServiceResolver.Resolve("catalog-api", null, this._root.FullName, TestContext.Current.CancellationToken));

        Assert.Equal(code, failure.Code);
        Assert.StartsWith(location, failure.Location, StringComparison.Ordinal);
        Assert.NotEmpty(failure.Action);
        Assert.Equal(before, WorkspaceFiles.Snapshot(this._root.FullName));
    }

    [Fact]
    public async Task ResolvesTeardownIdentityWithNoServiceFilesAndRejectsUnknownNames()
    {
        var token = TestContext.Current.CancellationToken;
        await File.WriteAllTextAsync(Path.Combine(this._root.FullName, "crucible.json"), ApiManifest, token);
        var before = WorkspaceFiles.Snapshot(this._root.FullName);

        Assert.Equal(this._root.FullName, ApiServiceResolver.ResolveIdentity("catalog-api", null, this._root.FullName, token));
        var unknown = Assert.Throws<WorkspaceException>(() => ApiServiceResolver.ResolveIdentity("Catalog-api", null, this._root.FullName, token));

        Assert.Equal("CRU-IDENTITY", unknown.Code);
        Assert.Equal(before, WorkspaceFiles.Snapshot(this._root.FullName));
    }

    [Fact]
    public async Task ValidateAcceptsAnEmptyServiceDirectoryThatCannotBeResolved()
    {
        _ = await this.CreateServiceDirectoryAsync(ApiManifest);
        var before = WorkspaceFiles.Snapshot(this._root.FullName);

        var validated = await CliProcess.RunAsync(this._root, "validate");
        var failure = Assert.Throws<WorkspaceException>(() => ApiServiceResolver.Resolve("catalog-api", null, this._root.FullName, TestContext.Current.CancellationToken));

        Assert.Equal(0, validated.ExitCode);
        Assert.Equal($"Valid workspace: {this._root.FullName} (1 services){Environment.NewLine}", validated.Stdout);
        Assert.Empty(validated.Stderr);
        Assert.Equal("CRU-IO", failure.Code);
        Assert.Contains($"/{ProjectFile}", failure.Location, StringComparison.Ordinal);
        Assert.Equal(before, WorkspaceFiles.Snapshot(this._root.FullName));
    }

    [Theory]
    [InlineData(null, "was not found")]
    [InlineData("service_catalog_api.Api.csproj", "expected spelling")]
    [InlineData(ProjectFile, "wrong entry type")]
    public async Task RejectsAProjectFileThatIsMissingMisCasedOrADirectory(string? entryName, string reason)
    {
        var service = await this.CreateServiceDirectoryAsync(ApiManifest);
        var project = service.CreateSubdirectory(ProjectDirectory);
        if (entryName == ProjectFile)
        {
            _ = project.CreateSubdirectory(entryName);
        }
        else if (entryName is not null)
        {
            await File.WriteAllTextAsync(Path.Combine(project.FullName, entryName), "<Project />", TestContext.Current.CancellationToken);
        }

        var before = WorkspaceFiles.Snapshot(this._root.FullName);
        var failure = Assert.Throws<WorkspaceException>(() => ApiServiceResolver.Resolve("catalog-api", null, this._root.FullName, TestContext.Current.CancellationToken));

        Assert.Equal("CRU-IO", failure.Code);
        Assert.Contains($"/{ProjectFile}", failure.Location, StringComparison.Ordinal);
        Assert.Contains(reason, failure.Message, StringComparison.Ordinal);
        Assert.Equal(before, WorkspaceFiles.Snapshot(this._root.FullName));
    }

    [Theory]
    [InlineData("src", false)]
    [InlineData(ProjectDirectory, false)]
    [InlineData(ProjectDirectory + "/" + ProjectFile, false)]
    [InlineData(ProjectDirectory + "/" + ProjectFile, true)]
    public async Task RejectsLinksInTheProjectPath(string relativeLink, bool dangling)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Requires Unix symlink support.");
        var service = await this.CreateServiceDirectoryAsync(ApiManifest);
        var link = Path.Combine(service.FullName, relativeLink);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        var target = Path.Combine(this._root.FullName, "link-target");
        var fileLink = relativeLink.EndsWith(".csproj", StringComparison.Ordinal);
        if (fileLink && !dangling)
        {
            await File.WriteAllTextAsync(target, "<Project />", TestContext.Current.CancellationToken);
        }
        else if (!fileLink)
        {
            _ = Directory.CreateDirectory(target);
        }

        var before = WorkspaceFiles.Snapshot(this._root.FullName);
        try
        {
            var entry = fileLink ? File.CreateSymbolicLink(link, target) : Directory.CreateSymbolicLink(link, target);

            var failure = Assert.Throws<WorkspaceException>(() => ApiServiceResolver.Resolve("catalog-api", null, this._root.FullName, TestContext.Current.CancellationToken));

            Assert.Equal("CRU-PATH", failure.Code);
            Assert.Contains($"/{ProjectFile}", failure.Location, StringComparison.Ordinal);
            Assert.Contains("symbolic links and reparse points", failure.Message, StringComparison.Ordinal);
            entry.Refresh();
            Assert.Equal(target, entry.LinkTarget);
        }
        finally
        {
            File.Delete(link);
        }

        Assert.Equal(before, WorkspaceFiles.Snapshot(this._root.FullName));
    }

    public void Dispose()
    {
        this._root.Delete(recursive: true);
    }

    private async Task<DirectoryInfo> CreateServiceDirectoryAsync(string manifest)
    {
        await File.WriteAllTextAsync(Path.Combine(this._root.FullName, "crucible.json"), manifest, TestContext.Current.CancellationToken);
        return this._root.CreateSubdirectory(ApiDirectory);
    }
}
