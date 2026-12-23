using System.Diagnostics;
using Crucible.Infrastructure;
using Xunit;

namespace Crucible.Core.Tests;

public sealed class LocalApiBuildContextTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("crucible-build-test-");

    [Theory]
    [InlineData(null)]
    [InlineData("custom/nested-service/catalog")]
    public async Task StagesOnlySelectedBuildInputs(string? customPath)
    {
        var (workspace, service, staging) = await this.CreateWorkspaceAsync(customPath);
        var cancellationToken = TestContext.Current.CancellationToken;
        var project = service.CreateSubdirectory("src/Service_catalog_api.Api");
        var additional = project.CreateSubdirectory("Features");
        await File.WriteAllTextAsync(Path.Combine(additional.FullName, "Route.cs"), "// additional source", cancellationToken);
        var excluded = new[]
        {
            Path.Combine(workspace.FullName, "root-note.txt"),
            Path.Combine(service.FullName, "unrelated.cs"),
            Path.Combine(service.FullName, "Dockerfile"),
            Path.Combine(service.FullName, ".dockerignore"),
            Path.Combine(project.FullName, ".env"),
            Path.Combine(project.FullName, "credentials.json"),
            Path.Combine(project.FullName, "secret.pem"),
            Path.Combine(project.CreateSubdirectory("bin").FullName, "BuildResult.cs"),
            Path.Combine(project.CreateSubdirectory("obj").FullName, "Generated.cs"),
            Path.Combine(project.CreateSubdirectory(".git").FullName, "Excluded.cs")
        };

        foreach (var file in excluded)
        {
            await File.WriteAllTextAsync(file, "synthetic excluded content", cancellationToken);
        }

        var before = WorkspaceFiles.Snapshot(workspace.FullName);
        string stagedPath;
        using (var staged = await LocalApiBuildContext.StageAsync(workspace.FullName, "catalog-api", staging.FullName, cancellationToken))
        {
            stagedPath = staged.DirectoryPath;
            Assert.Equal(staging.FullName, Directory.GetParent(stagedPath)?.FullName);
            string[] expected =
            [
                ".editorconfig", "Directory.Build.props", "Directory.Packages.props", "Dockerfile", "NuGet.Config", "global.json",
                "src/Service_catalog_api.Api/Features/Route.cs", "src/Service_catalog_api.Api/Greeting.cs",
                "src/Service_catalog_api.Api/Program.cs", "src/Service_catalog_api.Api/Service_catalog_api.Api.csproj"
            ];
            var actual = WorkspaceFiles.Snapshot(stagedPath).Where(entry => entry.Bytes is not null).ToArray();
            Assert.Equal(expected, actual.Select(entry => entry.Path));
            foreach (var (path, bytes) in actual.Where(entry => entry.Path != "Dockerfile"))
            {
                Assert.Equal(Convert.ToHexString(await File.ReadAllBytesAsync(Path.Combine(service.FullName, path), cancellationToken)), bytes);
            }

            var recipe = await File.ReadAllTextAsync(Path.Combine(stagedPath, "Dockerfile"), cancellationToken);
            Assert.Contains("dotnet restore \"src/Service_catalog_api.Api/Service_catalog_api.Api.csproj\"", recipe, StringComparison.Ordinal);
            Assert.Contains("""ENTRYPOINT ["dotnet", "Service_catalog_api.Api.dll"]""", recipe, StringComparison.Ordinal);
            Assert.DoesNotContain("synthetic excluded content", recipe, StringComparison.Ordinal);
        }

        Assert.False(Directory.Exists(stagedPath));
        Assert.Empty(staging.EnumerateFileSystemInfos());
        Assert.Equal(before, WorkspaceFiles.Snapshot(workspace.FullName));
    }

    [Fact]
    public async Task IgnoresWindowsHiddenSourceAndDirectories()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows Hidden attributes require a Windows filesystem.");
        var (workspace, service, staging) = await this.CreateWorkspaceAsync(null);
        var cancellationToken = TestContext.Current.CancellationToken;
        var project = service.CreateSubdirectory("src/Service_catalog_api.Api");
        var hiddenDirectory = project.CreateSubdirectory("HiddenFolder");
        var hiddenSource = Path.Combine(project.FullName, "HiddenNotes.cs");
        await File.WriteAllTextAsync(hiddenSource, "// excluded hidden file", cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(hiddenDirectory.FullName, "Unselected.cs"), "// excluded hidden directory", cancellationToken);
        File.SetAttributes(hiddenSource, File.GetAttributes(hiddenSource) | FileAttributes.Hidden);
        hiddenDirectory.Attributes |= FileAttributes.Hidden;

        using var staged = await LocalApiBuildContext.StageAsync(workspace.FullName, "catalog-api", staging.FullName, cancellationToken);
        var stagedProject = Path.Combine(staged.DirectoryPath, "src/Service_catalog_api.Api");
        Assert.True(File.Exists(Path.Combine(stagedProject, "Program.cs")));
        Assert.False(File.Exists(Path.Combine(stagedProject, "HiddenNotes.cs")));
        Assert.False(Directory.Exists(Path.Combine(stagedProject, "HiddenFolder")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReportsLockedStagingCleanupAndPreservesPrimaryError(bool canceled)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "The Windows file lock fixture prevents deleting an open file.");
        var (workspace, _, staging) = await this.CreateWorkspaceAsync(null);
        using var staged = await LocalApiBuildContext.StageAsync(workspace.FullName, "catalog-api", staging.FullName, TestContext.Current.CancellationToken);
        var token = new CancellationToken(canceled: true);
        Exception primaryError = canceled ? new OperationCanceledException(token) : new LocalStackException("Synthetic staging failure.");

        using (File.OpenRead(Path.Combine(staged.DirectoryPath, "Dockerfile")))
        {
            var result = Record.Exception(() => staged.DisposeAfterStagingFailure(primaryError));
            AggregateException errors;
            if (canceled)
            {
                var cancellation = Assert.IsType<OperationCanceledException>(result);
                Assert.Equal(token, cancellation.CancellationToken);
                errors = Assert.IsType<AggregateException>(cancellation.InnerException);
            }
            else
            {
                errors = Assert.IsType<AggregateException>(result);
            }

            Assert.Contains(staged.DirectoryPath, result.Message, StringComparison.Ordinal);
            Assert.Same(primaryError, errors.InnerExceptions[0]);
            Assert.IsAssignableFrom<IOException>(errors.InnerExceptions[1]);
            Assert.True(Directory.Exists(staged.DirectoryPath));
        }

        staged.Dispose();
        Assert.Empty(staging.EnumerateFileSystemInfos());
    }

    [Theory]
    [InlineData("missing", "Directory.Packages.props")]
    [InlineData("directory", "Directory.Packages.props")]
    [InlineData("wrong-case", "Directory.Packages.props")]
    [InlineData("unsupported-sdk", "global.json")]
    [InlineData("private-restore", "NuGet.Config")]
    public async Task RejectsInvalidRequiredInputAndRemovesPartialContext(string fault, string required)
    {
        var (workspace, service, staging) = await this.CreateWorkspaceAsync(null);
        var input = Path.Combine(service.FullName, required);
        var cancellationToken = TestContext.Current.CancellationToken;
        const string credential = "synthetic-sensitive-value";
        switch (fault)
        {
            case "missing":
                File.Delete(input);
                break;
            case "directory":
                File.Delete(input);
                Directory.CreateDirectory(input);
                break;
            case "wrong-case":
                File.Move(input, input + ".rename");
                File.Move(input + ".rename", Path.Combine(service.FullName, required.ToLowerInvariant()));
                break;
            case "unsupported-sdk":
                await File.WriteAllTextAsync(input, """{"sdk":{"version":"10.0.405","rollForward":"disable","allowPrerelease":false}}""", cancellationToken);
                break;
            case "private-restore":
                await File.WriteAllTextAsync(input, $"""
                    <configuration>
                      <packageSources><clear /><add key="nuget.org" value="https://api.nuget.org/v3/index.json" /></packageSources>
                      <packageSourceCredentials><nuget.org><add key="ClearTextPassword" value="{credential}" /></nuget.org></packageSourceCredentials>
                    </configuration>
                    """, cancellationToken);
                break;
        }

        var before = WorkspaceFiles.Snapshot(workspace.FullName);
        var error = await Assert.ThrowsAsync<LocalStackException>(() =>
            LocalApiBuildContext.StageAsync(workspace.FullName, "catalog-api", staging.FullName, cancellationToken));
        Assert.Contains(required, error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(credential, error.Message, StringComparison.Ordinal);
        Assert.Empty(staging.EnumerateFileSystemInfos());
        Assert.Equal(before, WorkspaceFiles.Snapshot(workspace.FullName));
    }

    [Fact]
    public async Task IgnoresUnselectedSymlinkAndRejectsLinkedSource()
    {
        var (workspace, service, staging) = await this.CreateWorkspaceAsync(null);
        var existing = Path.Combine(service.FullName, "src/Service_catalog_api.Api/Program.cs");
        var target = Path.Combine(this._root.FullName, "outside.txt");
        var cancellationToken = TestContext.Current.CancellationToken;
        await File.WriteAllTextAsync(target, "synthetic outside content", cancellationToken);
        var excluded = Path.Combine(Path.GetDirectoryName(existing)!, "private.txt");
        try
        {
            File.CreateSymbolicLink(excluded, target);
        }
        catch (Exception ex) when (OperatingSystem.IsWindows() && ex is IOException or UnauthorizedAccessException)
        {
            Assert.Skip("This Windows process cannot create symbolic links.");
        }

        using (var staged = await LocalApiBuildContext.StageAsync(workspace.FullName, "catalog-api", staging.FullName, cancellationToken))
        {
            Assert.DoesNotContain(WorkspaceFiles.Snapshot(staged.DirectoryPath), entry => entry.Path.EndsWith("/private.txt", StringComparison.Ordinal));
        }

        File.Delete(existing);
        File.CreateSymbolicLink(existing, target);
        var error = await Assert.ThrowsAsync<LocalStackException>(() =>
            LocalApiBuildContext.StageAsync(workspace.FullName, "catalog-api", staging.FullName, cancellationToken));
        Assert.Contains("Program.cs", error.Message, StringComparison.Ordinal);
        Assert.Empty(staging.EnumerateFileSystemInfos());
        Assert.Equal("synthetic outside content", await File.ReadAllTextAsync(target, cancellationToken));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RejectsNonordinarySourceBeforeReading(bool hardLink)
    {
        Assert.SkipWhen(!hardLink && OperatingSystem.IsWindows(), "A FIFO fixture requires a Unix filesystem.");
        var (workspace, service, staging) = await this.CreateWorkspaceAsync(null);
        var existing = Path.Combine(service.FullName, "src/Service_catalog_api.Api/Program.cs");
        var target = Path.Combine(this._root.FullName, "outside.txt");
        var cancellationToken = TestContext.Current.CancellationToken;
        await File.WriteAllTextAsync(target, "synthetic outside content", cancellationToken);
        File.Delete(existing);
        if (!hardLink)
        {
            await CreateFixtureAsync("mkfifo", existing);
        }
        else if (OperatingSystem.IsWindows())
        {
            await CreateFixtureAsync("fsutil.exe", "hardlink", "create", existing, target);
        }
        else
        {
            await CreateFixtureAsync("ln", target, existing);
        }

        var error = await Assert.ThrowsAsync<LocalStackException>(() =>
            LocalApiBuildContext.StageAsync(workspace.FullName, "catalog-api", staging.FullName, cancellationToken));
        Assert.Contains("Program.cs", error.Message, StringComparison.Ordinal);
        Assert.Empty(staging.EnumerateFileSystemInfos());
        Assert.Equal("synthetic outside content", await File.ReadAllTextAsync(target, cancellationToken));
    }

    [Fact]
    public async Task RefusesStagingInsideWorkspaceAndHonorsCancellation()
    {
        var (workspace, _, staging) = await this.CreateWorkspaceAsync(null);
        var before = WorkspaceFiles.Snapshot(workspace.FullName);
        await Assert.ThrowsAsync<LocalStackException>(() =>
            LocalApiBuildContext.StageAsync(workspace.FullName, "catalog-api", workspace.FullName, TestContext.Current.CancellationToken));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            LocalApiBuildContext.StageAsync(workspace.FullName, "catalog-api", staging.FullName, new CancellationToken(canceled: true)));
        Assert.Empty(staging.EnumerateFileSystemInfos());
        Assert.Equal(before, WorkspaceFiles.Snapshot(workspace.FullName));
    }

    public void Dispose() => this._root.Delete(recursive: true);

    private async Task<(DirectoryInfo Workspace, DirectoryInfo Service, DirectoryInfo Staging)> CreateWorkspaceAsync(string? customPath)
    {
        var workspace = this._root.CreateSubdirectory("workspace");
        var staging = this._root.CreateSubdirectory("staging");
        await RunCliAsync(workspace, "init");
        string[] create = ["service", "create", "catalog-api", "--template", "aspnet-api"];
        await RunCliAsync(workspace, customPath is null ? create : [.. create, "--path", customPath]);
        await RunCliAsync(workspace, "service", "create", "other-api", "--template", "aspnet-api");
        return (workspace, new DirectoryInfo(Path.Combine(workspace.FullName, customPath ?? "services/catalog-api")), staging);
    }

    private static async Task RunCliAsync(DirectoryInfo workspace, params string[] args)
    {
        var result = await CliProcess.RunAsync(workspace, args);
        Assert.True(result.ExitCode == 0, result.Stdout + result.Stderr);
    }

    private static async Task CreateFixtureAsync(string executable, params string[] arguments)
    {
        var start = new ProcessStartInfo(executable) { UseShellExecute = false };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not create the filesystem test fixture.");
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        Assert.Equal(0, process.ExitCode);
    }
}
