using System.Diagnostics;
using System.Text;
using Xunit;

namespace Crucible.Core.Tests;

public sealed class ValidateCommandTests : IDisposable
{
    private const string EmptyManifest = "{\n  \"schemaVersion\": 1,\n  \"services\": []\n}\n";
    private const string ApiManifest = """
        {
          "schemaVersion": 1,
          "services": [
            { "name": "catalog-api", "kind": "api", "path": "services/catalog-api" }
          ]
        }
        """;

    private readonly DirectoryInfo _invocation = Directory.CreateTempSubdirectory("crucible-validate-cli-");

    [Fact]
    public async Task ValidatesAnInitializedWorkspaceWithoutChangingIt()
    {
        var init = await CliProcess.RunAsync(this._invocation, "init");
        Assert.Equal(0, init.ExitCode);
        var manifest = Assert.Single(this._invocation.EnumerateFileSystemInfos());
        var bytes = await File.ReadAllBytesAsync(manifest.FullName, TestContext.Current.CancellationToken);

        var result = await CliProcess.RunAsync(this._invocation, "validate");

        AssertSuccess(result, this._invocation, 0);
        Assert.Equal(Encoding.UTF8.GetBytes(EmptyManifest), bytes);
        Assert.Equal(bytes, await File.ReadAllBytesAsync(manifest.FullName, TestContext.Current.CancellationToken));
        Assert.Single(this._invocation.EnumerateFileSystemInfos());
    }

    [Theory]
    [InlineData("relative")]
    [InlineData("absolute")]
    [InlineData("equals")]
    [InlineData("colon")]
    [InlineData("help-value")]
    [InlineData("workspace-value")]
    [InlineData("unicode-workspace")]
    public async Task ValidatesTheSelectedWorkspaceRelativeToInvocation(string mode)
    {
        var target = this._invocation.CreateSubdirectory(mode switch
        {
            "help-value" => "--help",
            "workspace-value" => "--workspace",
            "unicode-workspace" => "workspace café",
            _ => "workspace with spaces"
        });
        var service = target.CreateSubdirectory("services/catalog-api");
        var manifest = await WriteManifestAsync(target, ApiManifest);
        var arguments = mode switch
        {
            "absolute" => new[] { "--workspace", target.FullName },
            "equals" => new[] { $"--workspace={target.Name}" },
            "colon" => new[] { $"--workspace:{target.Name}" },
            _ => new[] { "--workspace", target.Name }
        };

        var result = await CliProcess.RunAsync(this._invocation, ["validate", .. arguments]);

        AssertSuccess(result, target, 1);
        Assert.Equal(Encoding.UTF8.GetBytes(ApiManifest), await File.ReadAllBytesAsync(manifest, TestContext.Current.CancellationToken));
        Assert.Equal(target.Name, Assert.Single(this._invocation.EnumerateFileSystemInfos()).Name);
        Assert.Empty(service.EnumerateFileSystemInfos());
    }

    [Fact]
    public async Task DoesNotSearchParentsOrRestoreAMissingManifest()
    {
        var parent = await WriteManifestAsync(this._invocation, EmptyManifest);
        var child = this._invocation.CreateSubdirectory("child");

        var result = await CliProcess.RunAsync(child, "validate");

        AssertFailure(result, "CRU-IO", "crucible.json $");
        Assert.Empty(child.EnumerateFileSystemInfos());
        Assert.Equal(Encoding.UTF8.GetBytes(EmptyManifest), await File.ReadAllBytesAsync(parent, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("""{"schemaVersion":1,"services":[]""", "CRU-SYNTAX", "crucible.json $ (line 1, column ")]
    [InlineData("""{"☃☃☃":4,!}""", "CRU-SYNTAX", "crucible.json $ (line 1, column 10)")]
    [InlineData("""{"schemaVersion":2,"services":[]}""", "CRU-VERSION", "crucible.json $.schemaVersion")]
    [InlineData("""{"schemaVersion":1,"services":[],"provider":"docker"}""", "CRU-SCHEMA", "crucible.json $.provider")]
    [InlineData("""{"schemaVersion":1,"services":[{"name":"A","kind":"api","path":"a"}]}""", "CRU-IDENTITY", "crucible.json $.services[0].name")]
    [InlineData("""{"schemaVersion":1,"services":[{"name":"a","kind":"api","path":"../outside"}]}""", "CRU-PATH", "crucible.json $.services[0].path")]
    [InlineData(ApiManifest, "CRU-IO", "crucible.json $.services[0].path")]
    public async Task ReportsManifestFailuresWithoutCreatingOrRepairingFiles(string input, string code, string field)
    {
        var manifest = await WriteManifestAsync(this._invocation, input);

        var result = await CliProcess.RunAsync(this._invocation, "validate");

        AssertFailure(result, code, field);
        Assert.Equal(Encoding.UTF8.GetBytes(input), await File.ReadAllBytesAsync(manifest, TestContext.Current.CancellationToken));
        Assert.Equal("crucible.json", Assert.Single(this._invocation.EnumerateFileSystemInfos()).Name);
    }

    [Fact]
    public async Task ReportsUnreadableManifestWithoutRepairingIt()
    {
        var manifest = this._invocation.CreateSubdirectory("crucible.json");

        var result = await CliProcess.RunAsync(this._invocation, "validate");

        AssertFailure(result, "CRU-IO", "crucible.json $");
        Assert.Empty(manifest.EnumerateFileSystemInfos());
    }

    [Fact]
    public async Task RejectsALinuxNamedPipeWithoutWaitingForAWriter()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Requires Linux named pipes.");
        var manifest = Path.Combine(this._invocation.FullName, "crucible.json");
        var startInfo = new ProcessStartInfo("mkfifo") { UseShellExecute = false };
        startInfo.ArgumentList.Add(manifest);
        using (var createPipe = Process.Start(startInfo) ?? throw new InvalidOperationException("Unable to create the manifest pipe."))
        {
            await createPipe.WaitForExitAsync(TestContext.Current.CancellationToken);
            Assert.Equal(0, createPipe.ExitCode);
        }

        var before = File.GetAttributes(manifest);
        var result = await CliProcess.RunAsync(this._invocation, "validate");

        AssertFailure(result, "CRU-IO", "crucible.json $");
        Assert.Contains("not a regular file", result.Stderr, StringComparison.Ordinal);
        Assert.Equal(before, File.GetAttributes(manifest));
        Assert.Equal("crucible.json", Assert.Single(this._invocation.EnumerateFileSystemInfos()).Name);
    }

    [Fact]
    public async Task ReportsAnExclusivelyLockedFileOnWindows()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Requires Windows file sharing enforcement.");
        var manifest = await WriteManifestAsync(this._invocation, EmptyManifest);
        using (File.Open(manifest, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var result = await CliProcess.RunAsync(this._invocation, "validate");
            AssertFailure(result, "CRU-IO", "crucible.json $");
        }

        Assert.Equal(Encoding.UTF8.GetBytes(EmptyManifest), await File.ReadAllBytesAsync(manifest, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RejectsAnExplicitEmptyWorkspacePath()
    {
        var manifest = await WriteManifestAsync(this._invocation, EmptyManifest);

        var result = await CliProcess.RunAsync(this._invocation, "validate", "--workspace", "");

        AssertFailure(result, "CRU-PATH", "workspace directory");
        Assert.Equal(Encoding.UTF8.GetBytes(EmptyManifest), await File.ReadAllBytesAsync(manifest, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReportsCasingMismatchEvenOnACaseInsensitiveFilesystem()
    {
        var manifest = await WriteManifestAsync(this._invocation, ApiManifest);
        var service = this._invocation.CreateSubdirectory("Services/catalog-api");

        var result = await CliProcess.RunAsync(this._invocation, "validate");

        AssertFailure(result, "CRU-PATH", "crucible.json $.services[0].path");
        Assert.Equal(Encoding.UTF8.GetBytes(ApiManifest), await File.ReadAllBytesAsync(manifest, TestContext.Current.CancellationToken));
        Assert.Equal("Services", service.Parent!.Name);
        Assert.Empty(service.EnumerateFileSystemInfos());
    }

    [Theory]
    [InlineData("manifest")]
    [InlineData("workspace")]
    [InlineData("ancestor")]
    [InlineData("service-parent")]
    [InlineData("service-leaf")]
    [InlineData("unregistered")]
    [InlineData("exact-case-sibling")]
    public async Task HandlesUnixLinksWithoutFollowingOrChangingThem(string fixture)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Requires Unix symlink support. Windows junctions are verified separately.");
        var workspace = this._invocation.CreateSubdirectory("workspace");
        var outside = this._invocation.CreateSubdirectory("outside");
        var selected = workspace.FullName;
        var manifest = await WriteManifestAsync(workspace, fixture is "service-parent" or "service-leaf" or "exact-case-sibling" ? ApiManifest : EmptyManifest);
        string link;

        switch (fixture)
        {
            case "manifest":
                var target = Path.Combine(outside.FullName, "valid.json");
                File.Move(manifest, target);
                manifest = target;
                link = Path.Combine(workspace.FullName, "crucible.json");
                _ = File.CreateSymbolicLink(link, target);
                break;
            case "workspace":
            case "ancestor":
                link = Path.Combine(this._invocation.FullName, "linked");
                _ = Directory.CreateSymbolicLink(link, fixture == "workspace" ? workspace.FullName : this._invocation.FullName);
                selected = fixture == "workspace" ? link : Path.Combine(link, workspace.Name);
                break;
            case "service-parent":
                link = Path.Combine(workspace.FullName, "services");
                _ = outside.CreateSubdirectory("catalog-api");
                _ = Directory.CreateSymbolicLink(link, outside.FullName);
                break;
            case "service-leaf":
                var parent = workspace.CreateSubdirectory("services");
                link = Path.Combine(parent.FullName, "catalog-api");
                _ = Directory.CreateSymbolicLink(link, Path.Combine(outside.FullName, "absent"));
                break;
            case "exact-case-sibling":
                _ = workspace.CreateSubdirectory("services/catalog-api");
                var differentlyCased = Path.Combine(workspace.FullName, "Services");
                Assert.SkipWhen(Directory.Exists(differentlyCased), "Requires a case-sensitive filesystem.");
                link = differentlyCased;
                _ = Directory.CreateSymbolicLink(link, outside.FullName);
                break;
            default:
                link = Path.Combine(workspace.FullName, "unregistered");
                _ = Directory.CreateSymbolicLink(link, Path.Combine(outside.FullName, "absent"));
                break;
        }

        try
        {
            var original = await File.ReadAllBytesAsync(manifest, TestContext.Current.CancellationToken);
            var target = new FileInfo(link).LinkTarget;
            var result = await CliProcess.RunAsync(this._invocation, "validate", "--workspace", selected);

            if (fixture is "unregistered" or "exact-case-sibling")
            {
                AssertSuccess(result, workspace, fixture == "unregistered" ? 0 : 1);
            }
            else
            {
                var location = fixture switch
                {
                    "manifest" => "crucible.json $",
                    "service-parent" or "service-leaf" => "crucible.json $.services[0].path",
                    _ => link
                };
                AssertFailure(result, "CRU-PATH", location);
            }

            Assert.NotNull(target);
            Assert.Equal(target, new FileInfo(link).LinkTarget);
            Assert.Equal(original, await File.ReadAllBytesAsync(manifest, TestContext.Current.CancellationToken));
            Assert.False(Directory.Exists(Path.Combine(outside.FullName, "absent")));
        }
        finally
        {
            File.Delete(link);
        }
    }

    [Theory]
    [InlineData("--help", "Validate crucible.json without changing files")]
    [InlineData("validate -h", "--workspace")]
    [InlineData("validate --help --unknown", "--workspace")]
    public async Task HelpSucceedsWithoutWorkspaceAccess(string invocation, string text)
    {
        var result = await CliProcess.RunAsync(this._invocation, invocation.Split(' '));

        Assert.Equal(0, result.ExitCode);
        Assert.Contains(text, result.Stdout, StringComparison.Ordinal);
        Assert.Empty(result.Stderr);
        Assert.Empty(this._invocation.EnumerateFileSystemInfos());
    }

    [Theory]
    [InlineData("Validate")]
    [InlineData("validate --workspace")]
    [InlineData("validate --Workspace .")]
    [InlineData("validate --unknown")]
    [InlineData("validate --workspace . --workspace .")]
    [InlineData("validate --workspace=. --workspace")]
    [InlineData("validate --workspace . --workspace=")]
    [InlineData("validate .")]
    [InlineData("validate -- --workspace .")]
    public async Task GrammarErrorsReturnUsageWithoutWorkspaceAccess(string invocation)
    {
        var result = await CliProcess.RunAsync(this._invocation, invocation.Split(' '));

        Assert.Equal(2, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.Contains("Usage:", result.Stderr, StringComparison.Ordinal);
        Assert.DoesNotContain("CRU-IO", result.Stderr, StringComparison.Ordinal);
        Assert.Empty(this._invocation.EnumerateFileSystemInfos());
    }

    public void Dispose()
    {
        this._invocation.Delete(recursive: true);
    }

    private static void AssertSuccess((int ExitCode, string Stdout, string Stderr) result, DirectoryInfo directory, int services)
    {
        Assert.Equal(0, result.ExitCode);
        Assert.Equal(FormattableString.Invariant($"Valid workspace: {directory.FullName} ({services} services){Environment.NewLine}"), result.Stdout);
        Assert.Empty(result.Stderr);
    }

    private static void AssertFailure((int ExitCode, string Stdout, string Stderr) result, string code, string field)
    {
        Assert.Equal(1, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.StartsWith($"error {code}: {field}", result.Stderr, StringComparison.Ordinal);
        Assert.Contains("; ", Assert.Single(result.Stderr.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)), StringComparison.Ordinal);
    }

    private static async Task<string> WriteManifestAsync(DirectoryInfo directory, string contents)
    {
        var path = Path.Combine(directory.FullName, "crucible.json");
        await File.WriteAllTextAsync(path, contents, TestContext.Current.CancellationToken);
        return path;
    }
}
