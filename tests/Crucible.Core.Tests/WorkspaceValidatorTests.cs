using System.Text;
using System.Text.Json;
using Crucible.Core.Workspaces;
using Xunit;

namespace Crucible.Core.Tests;

public sealed class WorkspaceValidatorTests : IDisposable
{
    private readonly DirectoryInfo _workspace = Directory.CreateTempSubdirectory("crucible-validate-core-");

    private string Manifest => Path.Combine(this._workspace.FullName, "crucible.json");

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void AcceptsTheApprovedFixturesWithoutChangingThem(int serviceCount)
    {
        var input = serviceCount == 0
            ? "{\n  \"schemaVersion\": 1,\n  \"services\": []\n}\n"
            : """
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
        var bytes = Encoding.UTF8.GetBytes(input);
        File.WriteAllBytes(this.Manifest, bytes);
        if (serviceCount == 1)
        {
            _ = this._workspace.CreateSubdirectory("services/catalog-api");
        }

        var sentinel = Path.Combine(this._workspace.FullName, "unregistered");
        File.WriteAllBytes(sentinel, [0, 255]);
        var entries = this.Entries();

        var result = WorkspaceValidator.Validate(null, this._workspace.FullName, TestContext.Current.CancellationToken);

        Assert.Equal((this._workspace.FullName, serviceCount), result);
        Assert.Equal(bytes, File.ReadAllBytes(this.Manifest));
        Assert.Equal(new byte[] { 0, 255 }, File.ReadAllBytes(sentinel));
        Assert.Equal(entries, this.Entries());
    }

    [Theory]
    [InlineData("""{"schemaVersion":1,"services":[]""", "CRU-SYNTAX", "crucible.json $ (line 1, column ")]
    [InlineData("{\n  \"schemaVersion\": 2,\n  \"schemaVersion\": 1}", "CRU-SYNTAX", "crucible.json $ (line 3, column 3)")]
    [InlineData("""{"schemaVersion":2,"services":[{"name":"a","na\u006de":"b"}]}""", "CRU-SYNTAX", "crucible.json $ (line 1, column 44)")]
    [InlineData("""{"☃☃☃":4,!}""", "CRU-SYNTAX", "crucible.json $ (line 1, column 10)")]
    [InlineData("""{"é":0,"é":1}""", "CRU-SYNTAX", "crucible.json $ (line 1, column 8)")]
    [InlineData("""{"schemaVersion":1,"services":[/* no */]}""", "CRU-SYNTAX", "crucible.json $ (line 1, column ")]
    [InlineData("""{"schemaVersion":1,"services":[],}""", "CRU-SYNTAX", "crucible.json $ (line 1, column ")]
    [InlineData("""{"schemaVersion":1,"\uD800":0}""", "CRU-SYNTAX", "crucible.json $ (line 1, column ")]
    [InlineData("""{"schemaVersion":2,"other":"\uDC00"}""", "CRU-SYNTAX", "crucible.json $ (line 1, column ")]
    [InlineData("", "CRU-SYNTAX", "crucible.json $ (line 1, column 1)")]
    [InlineData("[]", "CRU-SCHEMA", "crucible.json $")]
    [InlineData("{}", "CRU-SCHEMA", "crucible.json $.schemaVersion")]
    [InlineData("""{"schemaVersion":2,"services":[null],"extra":true}""", "CRU-VERSION", "crucible.json $.schemaVersion")]
    [InlineData("""{"schemaVersion":-1,"services":[]}""", "CRU-VERSION", "crucible.json $.schemaVersion")]
    [InlineData("""{"schemaVersion":999999999999999999999999999999999999999999}""", "CRU-VERSION", "crucible.json $.schemaVersion")]
    [InlineData("""{"schemaVersion":"1","services":[]}""", "CRU-SCHEMA", "crucible.json $.schemaVersion")]
    [InlineData("""{"schemaVersion":1.0,"services":[]}""", "CRU-SCHEMA", "crucible.json $.schemaVersion")]
    [InlineData("""{"schemaVersion":1e0,"services":[]}""", "CRU-SCHEMA", "crucible.json $.schemaVersion")]
    [InlineData("""{"schemaVersion":1,"services":null}""", "CRU-SCHEMA", "crucible.json $.services")]
    [InlineData("""{"schemaVersion":1}""", "CRU-SCHEMA", "crucible.json $.services")]
    [InlineData("""{"schemaVersion":1,"services":[],"provider":"docker"}""", "CRU-SCHEMA", "crucible.json $.provider")]
    [InlineData("""{"schemaVersion":1,"Services":[]}""", "CRU-SCHEMA", "crucible.json $.Services")]
    [InlineData("""{"schemaVersion":1,"services":[null]}""", "CRU-SCHEMA", "crucible.json $.services[0]")]
    [InlineData("""{"schemaVersion":1,"services":[{"name":"a","kind":"api"}]}""", "CRU-SCHEMA", "crucible.json $.services[0].path")]
    [InlineData("""{"schemaVersion":1,"services":[{"name":"a","kind":"api","path":false}]}""", "CRU-SCHEMA", "crucible.json $.services[0].path")]
    [InlineData("""{"schemaVersion":1,"services":[{"name":"a","kind":"API","path":"a"}]}""", "CRU-SCHEMA", "crucible.json $.services[0].kind")]
    [InlineData("""{"schemaVersion":1,"services":[{"name":"a","kind":"api","path":"a","Path":"a"}]}""", "CRU-SCHEMA", "crucible.json $.services[0].Path")]
    [InlineData("""{"schemaVersion":1,"services":[{"name":"Invalid","kind":"api","path":"../bad"},{"name":"b","kind":"api"}]}""", "CRU-SCHEMA", "crucible.json $.services[1].path")]
    [InlineData("""{"schemaVersion":1,"services":[{"name":"a","kind":"api","path":"missing"},{"name":"a","kind":"api","path":"b"}]}""", "CRU-IDENTITY", "crucible.json $.services[1].name")]
    [InlineData("""{"schemaVersion":1,"services":[{"name":"Invalid","kind":"api","path":"../bad"}]}""", "CRU-IDENTITY", "crucible.json $.services[0].name")]
    public void EnforcesSyntaxVersionSchemaAndSemanticPrecedence(string input, string code, string location)
    {
        this.AssertInvalid(Encoding.UTF8.GetBytes(input), code, location);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1a")]
    [InlineData("catalog-")]
    [InlineData("café")]
    [InlineData("con")]
    [InlineData("aux")]
    [InlineData("com9")]
    [InlineData("lpt1")]
    public void RejectsNonPortableServiceNames(string name)
    {
        var input = SingleService(name, "api");
        this.AssertInvalid(input, "CRU-IDENTITY", "crucible.json $.services[0].name");
    }

    [Theory]
    [InlineData("")]
    [InlineData("../outside")]
    [InlineData("/outside")]
    [InlineData("C:/outside")]
    [InlineData(@"services\catalog")]
    [InlineData("services//catalog")]
    [InlineData("services/../catalog")]
    [InlineData("services/./catalog")]
    [InlineData("services/con")]
    [InlineData("services/catalog/")]
    [InlineData("services/catalog api")]
    [InlineData("~/catalog")]
    [InlineData("$SERVICES/catalog")]
    public void RejectsNonPortableServicePaths(string path)
    {
        this.AssertInvalid(SingleService("catalog", path), "CRU-PATH", "crucible.json $.services[0].path");
    }

    [Theory]
    [InlineData("a", "a")]
    [InlineData("a", "a/b")]
    [InlineData("a/b", "a")]
    public void RejectsEqualAndNestedPaths(string path, string overlapping)
    {
        var input = JsonSerializer.SerializeToUtf8Bytes(new
        {
            schemaVersion = 1,
            services = new[] { Service("a", path), Service("b", overlapping) }
        });
        this.AssertInvalid(input, "CRU-PATH", "crucible.json $.services[1].path");
    }

    [Fact]
    public void AllowsDistinctComponentsAndPortableNameBoundaries()
    {
        var longestName = "a" + new string('0', 62);
        _ = this._workspace.CreateSubdirectory("a");
        _ = this._workspace.CreateSubdirectory("ab/com0");
        File.WriteAllBytes(this.Manifest, JsonSerializer.SerializeToUtf8Bytes(new
        {
            schemaVersion = 1,
            services = new[] { Service("a", "a"), Service(longestName, "ab/com0") }
        }));

        Assert.Equal(2, WorkspaceValidator.Validate(null, this._workspace.FullName, TestContext.Current.CancellationToken).ServiceCount);
        this.AssertInvalid(SingleService(longestName + "0", "a"), "CRU-IDENTITY", "crucible.json $.services[0].name");
    }

    [Fact]
    public void ChecksTheOriginalEncodingAndInclusiveByteLimit()
    {
        var content = """{"services":[],"schemaVersion":1}"""u8.ToArray();
        var bytes = new byte[1_048_576];
        bytes.AsSpan().Fill((byte)' ');
        Encoding.UTF8.Preamble.CopyTo(bytes);
        content.CopyTo(bytes, Encoding.UTF8.Preamble.Length);
        File.WriteAllBytes(this.Manifest, bytes);

        Assert.Equal(0, WorkspaceValidator.Validate(null, this._workspace.FullName, TestContext.Current.CancellationToken).ServiceCount);
        Assert.Equal(bytes, File.ReadAllBytes(this.Manifest));

        this.AssertInvalid([.. bytes, (byte)' '], "CRU-SCHEMA", "crucible.json $");
        this.AssertInvalid(
            [.. "{\"schemaVersion\":2,\"unknown\":\""u8, 0xC0, 0xAF, .. "\"}"u8],
            "CRU-SYNTAX",
            "crucible.json $ (line 1, column ");
    }

    [Theory]
    [InlineData(31, "CRU-VERSION")]
    [InlineData(32, "CRU-SYNTAX")]
    public void BoundsNestingBeforeCheckingVersion(int arrayDepth, string code)
    {
        var input = "{\"schemaVersion\":2,\"services\":" + new string('[', arrayDepth) + "0" + new string(']', arrayDepth) + "}";
        this.AssertInvalid(Encoding.UTF8.GetBytes(input), code, "crucible.json $");
    }

    [Theory]
    [InlineData("absent", "CRU-IO")]
    [InlineData("file", "CRU-IO")]
    [InlineData("different-case", "CRU-PATH")]
    public void RequiresAnOrdinaryDirectoryWithOrdinalSpelling(string fixture, string code)
    {
        switch (fixture)
        {
            case "file":
                _ = this._workspace.CreateSubdirectory("services");
                File.WriteAllBytes(Path.Combine(this._workspace.FullName, "services", "catalog"), [255]);
                break;
            case "different-case":
                _ = this._workspace.CreateSubdirectory("Services/catalog");
                break;
        }

        this.AssertInvalid(SingleService("catalog", "services/catalog"), code, "crucible.json $.services[0].path");
    }

    [Fact]
    public void ChecksSharedParentEntriesInManifestOrder()
    {
        _ = this._workspace.CreateSubdirectory("services/b");
        _ = this._workspace.CreateSubdirectory("services/A");
        var input = JsonSerializer.SerializeToUtf8Bytes(new
        {
            schemaVersion = 1,
            services = new[] { Service("b", "services/b"), Service("a", "services/a"), Service("c", "services/c") }
        });

        this.AssertInvalid(input, "CRU-PATH", "crucible.json $.services[1].path");
    }

    public void Dispose()
    {
        this._workspace.Delete(recursive: true);
    }

    private void AssertInvalid(byte[] bytes, string code, string location)
    {
        File.WriteAllBytes(this.Manifest, bytes);
        var entries = this.Entries();

        var error = Assert.Throws<WorkspaceException>(() => WorkspaceValidator.Validate(null, this._workspace.FullName, TestContext.Current.CancellationToken));

        Assert.Equal(code, error.Code);
        Assert.StartsWith(location, error.Location, StringComparison.Ordinal);
        Assert.NotEmpty(error.Action);
        Assert.Equal(bytes, File.ReadAllBytes(this.Manifest));
        Assert.Equal(entries, this.Entries());
    }

    private string[] Entries()
    {
        return Directory.GetFileSystemEntries(this._workspace.FullName, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToArray();
    }

    private static byte[] SingleService(string name, string path)
    {
        return JsonSerializer.SerializeToUtf8Bytes(new { schemaVersion = 1, services = new[] { Service(name, path) } });
    }

    private static object Service(string name, string path)
    {
        return new { name, kind = "api", path };
    }
}
