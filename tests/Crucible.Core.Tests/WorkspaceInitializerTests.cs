using Crucible.Core.Workspaces;
using Xunit;

namespace Crucible.Core.Tests;

public sealed class WorkspaceInitializerTests : IDisposable
{
    private readonly DirectoryInfo _invocationDirectory = Directory.CreateTempSubdirectory("crucible-init-core-");

    [Fact]
    public void WritesOnlyTheVersionOneFixture()
    {
        var workspace = WorkspaceInitializer.Initialize(null, this._invocationDirectory.FullName, TestContext.Current.CancellationToken);

        Assert.Equal(this._invocationDirectory.FullName, workspace);
        var entry = Assert.Single(this._invocationDirectory.EnumerateFileSystemInfos());
        Assert.Equal("crucible.json", entry.Name);
        Assert.Equal("{\n  \"schemaVersion\": 1,\n  \"services\": []\n}\n"u8.ToArray(), File.ReadAllBytes(entry.FullName));
    }

    [Fact]
    public void RemovesOnlyItsOwnFileAfterAPartialWriteFails()
    {
        var sentinel = Path.Combine(this._invocationDirectory.FullName, "unrelated");
        var error = Assert.Throws<WorkspaceException>(() => WorkspaceInitializer.Initialize(null, this._invocationDirectory.FullName, stream =>
        {
            stream.WriteByte(123);
            File.WriteAllBytes(sentinel, [0, 255]);
            throw new IOException("injected write failure");
        }, TestContext.Current.CancellationToken));

        Assert.Equal("CRU-IO", error.Code);
        Assert.Equal(Path.Combine(this._invocationDirectory.FullName, "crucible.json"), error.Location);
        Assert.Equal("unrelated", Assert.Single(this._invocationDirectory.EnumerateFileSystemInfos()).Name);
        Assert.Equal(new byte[] { 0, 255 }, File.ReadAllBytes(sentinel));
    }

    [Fact]
    public void CancellingBeforeCompletionRemovesTheOwnedFile()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var error = Assert.Throws<WorkspaceException>(() => WorkspaceInitializer.Initialize(null, this._invocationDirectory.FullName, stream =>
        {
            stream.WriteByte(123);
            cancellation.Cancel();
        }, cancellation.Token));

        Assert.Equal("CRU-CANCELLED", error.Code);
        Assert.Empty(this._invocationDirectory.EnumerateFileSystemInfos());
    }

    [Fact]
    public void CancellingBeforeInitializationLeavesTheDirectoryEmpty()
    {
        var cancelled = new CancellationToken(canceled: true);
        _ = Assert.Throws<OperationCanceledException>(() => WorkspaceInitializer.Initialize(null, this._invocationDirectory.FullName, cancelled));

        Assert.Empty(this._invocationDirectory.EnumerateFileSystemInfos());
    }

    [Theory]
    [InlineData("root")]
    [InlineData("ancestor")]
    [InlineData("dangling")]
    [InlineData("manifest")]
    public void RejectsSymbolicLinksWithoutChangingTheirTargets(string fixture)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Requires Unix symlink support. Windows junctions are verified separately.");

        var destination = this._invocationDirectory.CreateSubdirectory("destination");
        var invocationPath = this._invocationDirectory.FullName;
        var linkPath = Path.Combine(invocationPath, "linked");
        var selected = linkPath;
        if (fixture == "manifest")
        {
            selected = this._invocationDirectory.CreateSubdirectory("workspace").FullName;
            linkPath = Path.Combine(selected, "crucible.json");
            File.CreateSymbolicLink(linkPath, Path.Combine(destination.FullName, "absent"));
        }
        else
        {
            var target = fixture == "dangling" ? Path.Combine(destination.FullName, "absent") : destination.FullName;
            Directory.CreateSymbolicLink(linkPath, target);
            if (fixture == "ancestor")
            {
                _ = destination.CreateSubdirectory("child");
                selected = Path.Combine(linkPath, "child");
            }
        }

        try
        {
            var error = Assert.Throws<WorkspaceException>(() => WorkspaceInitializer.Initialize(selected, invocationPath, TestContext.Current.CancellationToken));

            Assert.Equal("CRU-PATH", error.Code);
            Assert.Equal(linkPath, error.Location);
            Assert.True((File.GetAttributes(linkPath) & FileAttributes.ReparsePoint) != 0);
            if (fixture == "ancestor")
            {
                Assert.Empty(Assert.IsType<DirectoryInfo>(Assert.Single(destination.EnumerateFileSystemInfos())).EnumerateFileSystemInfos());
            }
            else
            {
                Assert.Empty(destination.EnumerateFileSystemInfos());
            }
        }
        finally
        {
            File.Delete(linkPath);
        }
    }

    public void Dispose()
    {
        this._invocationDirectory.Delete(recursive: true);
    }
}
