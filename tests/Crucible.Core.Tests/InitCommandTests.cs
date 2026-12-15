using Xunit;

namespace Crucible.Core.Tests;

public sealed class InitCommandTests : IDisposable
{
    private readonly DirectoryInfo _invocationDirectory = Directory.CreateTempSubdirectory("crucible-init-cli-");

    [Fact]
    public async Task InitializesTheInvocationDirectoryByDefaultAndRejectsARepeat()
    {
        var result = await CliProcess.RunAsync(this._invocationDirectory, "init");

        AssertSuccess(result, this._invocationDirectory);
        var manifest = AssertManifest(this._invocationDirectory);
        var initialBytes = await File.ReadAllBytesAsync(manifest, TestContext.Current.CancellationToken);

        result = await CliProcess.RunAsync(this._invocationDirectory, "init");

        Assert.Equal(1, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.Equal($"error CRU-CONFLICT: {this._invocationDirectory.FullName}: target is not empty; choose an empty directory.{Environment.NewLine}", result.Stderr);
        Assert.Equal(initialBytes, await File.ReadAllBytesAsync(manifest, TestContext.Current.CancellationToken));
        Assert.Single(this._invocationDirectory.EnumerateFileSystemInfos());
    }

    [Theory]
    [InlineData("relative")]
    [InlineData("absolute")]
    [InlineData("end-of-options")]
    public async Task InitializesOnlyTheExplicitDirectory(string mode)
    {
        var target = this._invocationDirectory.CreateSubdirectory(mode == "end-of-options" ? "--help" : "workspace with spaces");
        var arguments = mode switch
        {
            "absolute" => new[] { "init", target.FullName },
            "end-of-options" => new[] { "init", "--", target.Name },
            _ => new[] { "init", target.Name }
        };

        var result = await CliProcess.RunAsync(this._invocationDirectory, arguments);

        AssertSuccess(result, target);
        _ = AssertManifest(target);
        Assert.Equal(target.Name, Assert.Single(this._invocationDirectory.EnumerateFileSystemInfos()).Name);
    }

    [Theory]
    [InlineData("missing", "CRU-IO")]
    [InlineData("regular-file", "CRU-IO")]
    [InlineData("occupied", "CRU-CONFLICT")]
    [InlineData("", "CRU-PATH")]
    public async Task RejectsAnUnusableDirectoryAndPreservesExistingBytes(string directory, string code)
    {
        var occupied = this._invocationDirectory.CreateSubdirectory("occupied");
        var hidden = Path.Combine(occupied.FullName, ".keep");
        var file = Path.Combine(this._invocationDirectory.FullName, "regular-file");
        byte[] hiddenBytes = [0, 127, 255];
        byte[] fileBytes = [17, 255, 81];
        var cancellationToken = TestContext.Current.CancellationToken;
        await File.WriteAllBytesAsync(hidden, hiddenBytes, cancellationToken);
        await File.WriteAllBytesAsync(file, fileBytes, cancellationToken);
        if (OperatingSystem.IsWindows())
        {
            File.SetAttributes(hidden, File.GetAttributes(hidden) | FileAttributes.Hidden);
        }

        var result = await CliProcess.RunAsync(this._invocationDirectory, "init", directory);

        Assert.Equal(1, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.StartsWith($"error {code}: ", result.Stderr, StringComparison.Ordinal);
        Assert.Equal(hiddenBytes, await File.ReadAllBytesAsync(hidden, cancellationToken));
        Assert.Equal(fileBytes, await File.ReadAllBytesAsync(file, cancellationToken));
        Assert.Equal(".keep", Assert.Single(occupied.EnumerateFileSystemInfos()).Name);
        string[] expectedEntries = ["occupied", "regular-file"];
        Assert.Equal(expectedEntries, this._invocationDirectory.EnumerateFileSystemInfos().Select(entry => entry.Name).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("--help", "Initialize an existing empty directory")]
    [InlineData("init -h", "[<directory>]")]
    [InlineData("init --help --unknown", "[<directory>]")]
    public async Task HelpReturnsSuccessAndNeverInitializes(string invocation, string expectedText)
    {
        var result = await CliProcess.RunAsync(this._invocationDirectory, invocation.Split(' '));

        Assert.Equal(0, result.ExitCode);
        Assert.Contains(expectedText, result.Stdout, StringComparison.Ordinal);
        Assert.Empty(result.Stderr);
        Assert.Empty(this._invocationDirectory.EnumerateFileSystemInfos());
    }

    [Theory]
    [InlineData("", "crucible")]
    [InlineData("Init", "crucible")]
    [InlineData("init --workspace .", "crucible init")]
    [InlineData("init --force", "crucible init")]
    [InlineData("init --force --", "crucible init")]
    [InlineData("init --version", "crucible init")]
    [InlineData("init . extra", "crucible init")]
    [InlineData("init -hh", "crucible init")]
    [InlineData("[parse] init", "crucible")]
    public async Task GrammarFailuresReturnUsageAndNeverInitialize(string invocation, string usage)
    {
        var result = await CliProcess.RunAsync(this._invocationDirectory, invocation.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        Assert.Equal(2, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.Contains("Usage:", result.Stderr, StringComparison.Ordinal);
        Assert.Contains(usage, result.Stderr, StringComparison.Ordinal);
        Assert.Empty(this._invocationDirectory.EnumerateFileSystemInfos());
    }

    [Fact]
    public async Task AResponseFileIsNotExpanded()
    {
        var file = Path.Combine(this._invocationDirectory.FullName, "args.rsp");
        await File.WriteAllTextAsync(file, "--help", TestContext.Current.CancellationToken);

        var result = await CliProcess.RunAsync(this._invocationDirectory, "@args.rsp");

        Assert.Equal(2, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.Contains("@args.rsp", result.Stderr, StringComparison.Ordinal);
        Assert.Equal("args.rsp", Assert.Single(this._invocationDirectory.EnumerateFileSystemInfos()).Name);
        Assert.Equal("--help", await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RootVersionDoesNotInitialize()
    {
        var result = await CliProcess.RunAsync(this._invocationDirectory, "--version");

        Assert.Equal(0, result.ExitCode);
        Assert.Matches(@"^\d+\.\d+\.\d+", result.Stdout);
        Assert.Empty(result.Stderr);
        Assert.Empty(this._invocationDirectory.EnumerateFileSystemInfos());
    }

    public void Dispose()
    {
        this._invocationDirectory.Delete(recursive: true);
    }

    private static void AssertSuccess((int ExitCode, string Stdout, string Stderr) result, DirectoryInfo directory)
    {
        Assert.Equal(0, result.ExitCode);
        Assert.Equal($"Initialized workspace: {directory.FullName}{Environment.NewLine}", result.Stdout);
        Assert.Empty(result.Stderr);
    }

    private static string AssertManifest(DirectoryInfo directory)
    {
        var entry = Assert.Single(directory.EnumerateFileSystemInfos());
        Assert.Equal("crucible.json", entry.Name);
        Assert.Equal("{\n  \"schemaVersion\": 1,\n  \"services\": []\n}\n"u8.ToArray(), File.ReadAllBytes(entry.FullName));
        return entry.FullName;
    }
}
