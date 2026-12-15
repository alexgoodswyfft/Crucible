using System.Text;
using Crucible.Core.Workspaces;
using Xunit;

namespace Crucible.Core.Tests;

public sealed class ServiceCreatorFaultTests : IDisposable
{
    private const string ServicePath = "services/team/catalog-api";
    private readonly DirectoryInfo _workspace = Directory.CreateTempSubdirectory("crucible-create-fault-");
    private readonly byte[] _original = """{"services":[{"path":"services/previous","name":"previous","kind":"api"}],"schemaVersion":1}"""u8.ToArray();

    public ServiceCreatorFaultTests()
    {
        _ = this._workspace.CreateSubdirectory("services/previous");
        _ = this._workspace.CreateSubdirectory("services/empty");
        File.WriteAllBytes(this.Manifest, this._original);
        File.WriteAllBytes(this.At("services/previous/project.txt"), [0, 255]);
        File.WriteAllBytes(this.At("unrelated.bin"), [1, 254]);
    }

    private string Manifest => this.At("crucible.json");

    private string Destination => this.At(ServicePath);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PartialWritesRollBackBothStagingAndCandidateFiles(bool failWritingCandidate)
    {
        var entries = this.Entries();
        var operations = new ServiceCreationOperations
        {
            Write = (stream, bytes) =>
            {
                var file = Assert.IsType<FileStream>(stream);
                if (file.Name.EndsWith(".tmp", StringComparison.Ordinal) == failWritingCandidate)
                {
                    stream.Write(bytes.Span[..1]);
                    throw new IOException("injected partial write");
                }

                stream.Write(bytes.Span);
            }
        };

        var error = Assert.Throws<WorkspaceException>(() => this.Create(operations));

        Assert.Equal("CRU-IO", error.Code);
        Assert.Equal(entries, this.Entries());
        this.AssertOriginalBytes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FailureAfterPublicationAndBeforeReplacementRollsBack(bool cancel)
    {
        var entries = this.Entries();
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var operations = new ServiceCreationOperations
        {
            ReplaceManifest = (candidate, manifest) =>
            {
                Assert.Equal(this.Manifest, manifest);
                Assert.Equal(13, Directory.GetFiles(this.Destination, "*", SearchOption.AllDirectories).Length);
                Assert.Contains("catalog-api", File.ReadAllText(candidate), StringComparison.Ordinal);
                this.AssertOriginalBytes();
                if (cancel)
                {
                    cancellation.Cancel();
                    cancellation.Token.ThrowIfCancellationRequested();
                }

                throw new IOException("injected replacement failure");
            }
        };

        var error = Assert.Throws<WorkspaceException>(() => this.Create(operations, cancellation.Token));

        Assert.Equal(cancel ? "CRU-CANCELLED" : "CRU-IO", error.Code);
        Assert.Equal(entries, this.Entries());
        this.AssertOriginalBytes();
    }

    [Fact]
    public void CancellationDuringCandidateWriteRollsBackBeforePublication()
    {
        var entries = this.Entries();
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var operations = new ServiceCreationOperations
        {
            Write = (stream, bytes) =>
            {
                stream.Write(bytes.Span);
                if (Assert.IsType<FileStream>(stream).Name.EndsWith(".tmp", StringComparison.Ordinal))
                {
                    Assert.False(Directory.Exists(this.Destination));
                    cancellation.Cancel();
                }
            }
        };

        var error = Assert.Throws<WorkspaceException>(() => this.Create(operations, cancellation.Token));

        Assert.Equal("CRU-CANCELLED", error.Code);
        Assert.Equal(entries, this.Entries());
        this.AssertOriginalBytes();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("cancellation")]
    [InlineData("io")]
    public void ConfirmedCandidateRemainsRegisteredWhenReplacementReportsALateFailure(string? failure)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var operations = new ServiceCreationOperations
        {
            ReplaceManifest = (candidate, manifest) =>
            {
                File.Replace(candidate, manifest, destinationBackupFileName: null);
                if (failure == "io")
                {
                    throw new IOException("injected failure after replacement");
                }

                cancellation.Cancel();
                if (failure == "cancellation")
                {
                    cancellation.Token.ThrowIfCancellationRequested();
                }
            }
        };

        var result = this.Create(operations, cancellation.Token);

        Assert.Equal(ServicePath, result.Path);
        Assert.Empty(result.RetainedPaths);
        Assert.Equal(2, WorkspaceValidator.Validate(null, this._workspace.FullName, TestContext.Current.CancellationToken).ServiceCount);
        Assert.Equal(13, Directory.GetFiles(this.Destination, "*", SearchOption.AllDirectories).Length);
        Assert.DoesNotContain(this.Entries(), entry => entry.Contains(".crucible-", StringComparison.Ordinal));
        this.AssertExistingBytes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UnconfirmedReplacementReportsAllOwnedPathsAndRetainsData(bool unreadableManifest)
    {
        var otherBytes = """{"schemaVersion":1,"services":[]}"""u8.ToArray();
        var operations = new ServiceCreationOperations
        {
            ReplaceManifest = (candidate, manifest) =>
            {
                Assert.True(File.Exists(candidate));
                if (unreadableManifest)
                {
                    File.Delete(manifest);
                    _ = Directory.CreateDirectory(manifest);
                }
                else
                {
                    File.WriteAllBytes(manifest, otherBytes);
                }

                throw new IOException("injected unconfirmed replacement");
            }
        };

        var error = Assert.Throws<WorkspaceException>(() => this.Create(operations));

        Assert.Equal("CRU-IO", error.Code);
        Assert.Contains("indeterminate", error.Message, StringComparison.Ordinal);
        Assert.Contains(this.Destination, error.Action, StringComparison.Ordinal);
        Assert.Contains(this.At("services/team"), error.Action, StringComparison.Ordinal);
        var candidate = Assert.Single(Directory.EnumerateFiles(this._workspace.FullName, ".crucible-*.tmp"));
        Assert.Contains(candidate, error.Action, StringComparison.Ordinal);
        Assert.Contains("catalog-api", File.ReadAllText(candidate), StringComparison.Ordinal);
        Assert.Equal(13, Directory.GetFiles(this.Destination, "*", SearchOption.AllDirectories).Length);
        if (unreadableManifest)
        {
            Assert.Empty(Directory.EnumerateFileSystemEntries(this.Manifest));
        }
        else
        {
            Assert.Equal(otherBytes, File.ReadAllBytes(this.Manifest));
        }

        this.AssertExistingBytes();
    }

    [Fact]
    public void FailedCleanupPreservesUnrelatedBytesAndRetryRejectsTheRetainedDirectory()
    {
        const string localFileName = "local-notes.txt";
        var generatedFile = Path.Combine(this.Destination, "README.md");
        var localFile = Path.Combine(this.Destination, localFileName);
        byte[] localBytes = [2, 253];
        var operations = new ServiceCreationOperations
        {
            ReplaceManifest = (_, _) =>
            {
                File.WriteAllBytes(localFile, localBytes);
                throw new IOException("injected replacement failure");
            },
            Delete = (path, isDirectory) =>
            {
                if (string.Equals(path, generatedFile, StringComparison.Ordinal))
                {
                    throw new IOException("injected cleanup failure");
                }

                if (isDirectory)
                {
                    Directory.Delete(path);
                }
                else
                {
                    File.Delete(path);
                }
            }
        };

        var error = Assert.Throws<WorkspaceException>(() => this.Create(operations));

        Assert.Equal("CRU-IO", error.Code);
        Assert.Contains(generatedFile, error.Action, StringComparison.Ordinal);
        Assert.Equal(new[] { generatedFile, localFile }.Order(StringComparer.Ordinal), Directory.GetFileSystemEntries(this.Destination).Order(StringComparer.Ordinal));
        Assert.Equal(localBytes, File.ReadAllBytes(localFile));
        this.AssertOriginalBytes();

        var generatedBytes = File.ReadAllBytes(generatedFile);
        var entries = this.Entries();
        var retryError = Assert.Throws<WorkspaceException>(() => this.Create(new ServiceCreationOperations()));

        Assert.Equal("CRU-CONFLICT", retryError.Code);
        Assert.Equal(entries, this.Entries());
        Assert.Equal(generatedBytes, File.ReadAllBytes(generatedFile));
        Assert.Equal(localBytes, File.ReadAllBytes(localFile));
        this.AssertOriginalBytes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InterveningEditsAreDetectedBeforePublishing(bool editManifest)
    {
        var otherBytes = """{"schemaVersion":1,"services":[]}"""u8.ToArray();
        var operations = new ServiceCreationOperations
        {
            Write = (stream, bytes) =>
            {
                stream.Write(bytes.Span);
                if (Assert.IsType<FileStream>(stream).Name.EndsWith(".tmp", StringComparison.Ordinal))
                {
                    if (editManifest)
                    {
                        File.WriteAllBytes(this.Manifest, otherBytes);
                    }
                    else
                    {
                        _ = Directory.CreateDirectory(this.Destination);
                    }
                }
            }
        };

        var error = Assert.Throws<WorkspaceException>(() => this.Create(operations));

        Assert.Equal("CRU-CONFLICT", error.Code);
        if (editManifest)
        {
            Assert.Equal(otherBytes, File.ReadAllBytes(this.Manifest));
            Assert.False(Directory.Exists(this.Destination));
            var candidate = Assert.Single(Directory.EnumerateFiles(this._workspace.FullName, ".crucible-*.tmp"));
            Assert.Contains(candidate, error.Action, StringComparison.Ordinal);
            this.AssertExistingBytes();
        }
        else
        {
            Assert.Empty(Directory.EnumerateFileSystemEntries(this.Destination));
            Assert.DoesNotContain(this.Entries(), entry => entry.Contains(".crucible-", StringComparison.Ordinal));
            this.AssertOriginalBytes();
        }
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("unreadable")]
    [InlineData("unresolved")]
    public void AssetFailureLeavesTheWorkspaceUnchanged(string failure)
    {
        var entries = this.Entries();
        var operations = new ServiceCreationOperations
        {
            OpenAsset = asset => asset.Name == "README.md" ? failure switch
            {
                "missing" => throw new InvalidOperationException("injected missing asset"),
                "unreadable" => throw new IOException("injected unreadable asset"),
                _ => new MemoryStream("{{Unresolved}\n"u8.ToArray())
            } : asset.Open()
        };

        var error = Assert.Throws<WorkspaceException>(() => this.Create(operations));
        Assert.Equal("CRU-INTERNAL", error.Code);
        Assert.Contains("README.md", error.Location, StringComparison.Ordinal);
        Assert.Equal(entries, this.Entries());
        this.AssertOriginalBytes();
    }

    [Fact]
    public void CleanupWarningLeavesConfirmedRegistrationAndReportsTheTemporaryFile()
    {
        var operations = new ServiceCreationOperations
        {
            ReplaceManifest = (candidate, manifest) =>
            {
                File.Replace(candidate, manifest, destinationBackupFileName: null);
                File.Copy(manifest, candidate);
            },
            Delete = (_, _) => throw new IOException("injected cleanup failure")
        };

        var result = this.Create(operations);
        Assert.Equal(ServicePath, result.Path);
        var temporary = Assert.Single(result.RetainedPaths);
        Assert.Equal(temporary, Assert.Single(Directory.EnumerateFiles(this._workspace.FullName, ".crucible-*.tmp")));
        Assert.Equal(File.ReadAllBytes(this.Manifest), File.ReadAllBytes(temporary));
        Assert.Equal(2, WorkspaceValidator.Validate(null, this._workspace.FullName, TestContext.Current.CancellationToken).ServiceCount);
        Assert.Equal(13, Directory.GetFiles(this.Destination, "*", SearchOption.AllDirectories).Length);
        this.AssertExistingBytes();
    }

    [Fact]
    public void AnOverlongNestedPathFailsBeforeWritingAnything()
    {
        var entries = this.Entries();
        var path = string.Join('/', Enumerable.Repeat("a", 30_000)) + "/new-api";
        var error = Assert.Throws<WorkspaceException>(() => ServiceCreator.Create(
            "new-api", "aspnet-api", path, null, this._workspace.FullName, TestContext.Current.CancellationToken));
        Assert.Equal("CRU-PATH", error.Code);
        Assert.Equal(entries, this.Entries());
        this.AssertOriginalBytes();
    }

    [Fact]
    public void RejectsAProjectPathThatFitsInStagingButExceedsThePublishedLimit()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "This fixture uses the Linux filesystem path limit.");

        const string project = "tests/Service_catalog_api.Api.Tests/Service_catalog_api.Api.Tests.csproj";
        // The 42-character staging leaf makes the same project path 21 bytes shorter.
        const int finalProjectBytes = 4_112;
        var destinationName = new string('b', 63);
        var parentBytes = finalProjectBytes - Encoding.UTF8.GetByteCount(this._workspace.FullName) - destinationName.Length - project.Length - 3;
        var components = new List<string>();
        while (parentBytes > 63)
        {
            components.Add(new string('a', 62));
            parentBytes -= 63;
        }

        components.Add(new string('a', parentBytes));
        var parent = string.Join('/', components);
        var directory = this._workspace.CreateSubdirectory(parent);
        var entries = this.Entries();
        var path = $"{parent}/{destinationName}";
        var operations = new ServiceCreationOperations
        {
            Write = (_, _) => Assert.Fail("A generated file path should be rejected before staging.")
        };

        var error = Assert.Throws<WorkspaceException>(() => ServiceCreator.Create(
            "catalog-api", "aspnet-api", path, null, this._workspace.FullName, operations, TestContext.Current.CancellationToken));

        Assert.Equal("CRU-PATH", error.Code);
        Assert.Equal("crucible.json $.services[1].path", error.Location);
        Assert.Empty(directory.EnumerateFileSystemInfos());
        Assert.Equal(entries, this.Entries());
        this.AssertOriginalBytes();
    }

    public void Dispose()
    {
        this._workspace.Delete(recursive: true);
    }

    private (string Path, IReadOnlyList<string> RetainedPaths) Create(ServiceCreationOperations operations, CancellationToken? cancellationToken = null)
    {
        return ServiceCreator.Create("catalog-api", "aspnet-api", ServicePath, null, this._workspace.FullName, operations, cancellationToken ?? TestContext.Current.CancellationToken);
    }

    private string At(string path)
    {
        return Path.Combine(this._workspace.FullName, path.Replace('/', Path.DirectorySeparatorChar));
    }

    private string[] Entries()
    {
        return Directory.GetFileSystemEntries(this._workspace.FullName, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToArray();
    }

    private void AssertOriginalBytes()
    {
        Assert.Equal(this._original, File.ReadAllBytes(this.Manifest));
        this.AssertExistingBytes();
    }

    private void AssertExistingBytes()
    {
        Assert.Equal(new byte[] { 0, 255 }, File.ReadAllBytes(this.At("services/previous/project.txt")));
        Assert.Equal(new byte[] { 1, 254 }, File.ReadAllBytes(this.At("unrelated.bin")));
        Assert.Empty(Directory.EnumerateFileSystemEntries(this.At("services/empty")));
    }
}
