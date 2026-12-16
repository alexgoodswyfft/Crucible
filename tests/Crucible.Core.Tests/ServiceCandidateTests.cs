using System.Text.Json;
using Crucible.Core.Workspaces;
using Xunit;

namespace Crucible.Core.Tests;

public sealed class ServiceCandidateTests
{
    private const int Limit = 1_048_576;
    private const string NewPath = "unregistered/new-api";
    private static readonly JsonSerializerOptions Minified = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private static readonly JsonSerializerOptions Indented = new(Minified) { WriteIndented = true, NewLine = "\n" };

    [Fact]
    public async Task EnforcesTheLimitOnTheExactNormalizedAppendBeforeMutation()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = Directory.CreateTempSubdirectory("crucible-create-limit-");
        try
        {
            var manifest = Path.Combine(workspace.FullName, "crucible.json");
            var registered = workspace.CreateSubdirectory($"registered/{new string('a', 63)}/{new string('b', 63)}");
            var entries = Enumerable.Range(0, 4_200).Select(index =>
            {
                var name = FormattableString.Invariant($"s{index:D5}");
                _ = registered.CreateSubdirectory(name);
                var path = Path.GetRelativePath(workspace.FullName, Path.Combine(registered.FullName, name)).Replace('\\', '/');
                return new Entry(name, "api", path);
            }).ToArray();
            var added = new Entry("new-api", "api", NewPath);
            var appendLength = Normalize([.. entries, added]).Length - Normalize(entries).Length;
            var existingEntries = workspace.EnumerateFileSystemInfos().Select(item => item.Name).Append("crucible.json").Order(StringComparer.Ordinal).ToArray();
            var sentinel = Path.Combine(registered.FullName, "s00000", "data");
            await File.WriteAllBytesAsync(sentinel, [0, 255], cancellationToken);

            var normalizedOverflow = PadTo(entries, Limit + 1);
            Assert.Equal(Limit + 1, Normalize(normalizedOverflow).Length);
            await AssertRejectedAsync(Serialize(normalizedOverflow, Minified));

            var appendOverflow = PadTo(entries, Limit);
            var appendInput = Normalize(appendOverflow);
            Assert.Equal(Limit, appendInput.Length);
            Assert.Equal(Limit + appendLength, Normalize([.. appendOverflow, added]).Length);
            await AssertRejectedAsync(appendInput);

            var oneByteOver = PadTo(entries, Limit + 1 - appendLength);
            Assert.Equal(Limit + 1, Normalize([.. oneByteOver, added]).Length);
            await AssertRejectedAsync(Serialize(oneByteOver, Minified));
            var unopened = new ServiceCreationOperations
            {
                OpenAsset = _ => throw new InvalidOperationException("rendering started before the candidate bound was checked")
            };
            var overflow = Assert.Throws<WorkspaceException>(() => ServiceCreator.Create(
                added.Name, "aspnet-api", NewPath, null, workspace.FullName, unopened, cancellationToken));
            Assert.Equal("CRU-SCHEMA", overflow.Code);

            var exact = PadTo(entries, Limit - appendLength);
            var expected = Normalize([.. exact, added]);
            Assert.Equal(Limit, expected.Length);
            await File.WriteAllBytesAsync(manifest, Serialize(exact, Minified), cancellationToken);
            var result = await CliProcess.RunAsync(workspace, "service", "create", added.Name, "--template", "aspnet-api", "--path", NewPath);
            Assert.True(result.ExitCode == 0, result.Stderr);
            Assert.Equal($"Created service: new-api ({NewPath}){Environment.NewLine}", result.Stdout);
            Assert.Empty(result.Stderr);
            Assert.Equal(expected, await File.ReadAllBytesAsync(manifest, cancellationToken));
            Assert.Empty(workspace.EnumerateFileSystemInfos(".crucible-*"));
            Assert.Equal("new-api", Assert.Single(new DirectoryInfo(Path.Combine(workspace.FullName, "unregistered")).EnumerateFileSystemInfos()).Name);
            var validation = await CliProcess.RunAsync(workspace, "validate");
            Assert.True(validation.ExitCode == 0, validation.Stderr);
            Assert.EndsWith($"(4201 services){Environment.NewLine}", validation.Stdout, StringComparison.Ordinal);
            Assert.Empty(validation.Stderr);
            Assert.Equal(expected, await File.ReadAllBytesAsync(manifest, cancellationToken));
            Assert.Equal(new byte[] { 0, 255 }, await File.ReadAllBytesAsync(sentinel, cancellationToken));

            async Task AssertRejectedAsync(byte[] input)
            {
                Assert.True(input.Length <= Limit);
                await File.WriteAllBytesAsync(manifest, input, cancellationToken);
                var validation = WorkspaceValidator.Validate(null, workspace.FullName, cancellationToken);
                Assert.Equal(entries.Length, validation.ServiceCount);
                var rejection = await CliProcess.RunAsync(workspace, "service", "create", added.Name, "--template", "aspnet-api", "--path", NewPath);
                Assert.Equal(1, rejection.ExitCode);
                Assert.Empty(rejection.Stdout);
                Assert.StartsWith("error CRU-SCHEMA: crucible.json $: manifest exceeds 1,048,576 bytes", rejection.Stderr, StringComparison.Ordinal);
                Assert.Equal(input, await File.ReadAllBytesAsync(manifest, cancellationToken));
                Assert.Equal(existingEntries, workspace.EnumerateFileSystemInfos().Select(item => item.Name).Order(StringComparer.Ordinal));
                Assert.Equal(new byte[] { 0, 255 }, await File.ReadAllBytesAsync(sentinel, cancellationToken));
            }
        }
        finally
        {
            workspace.Delete(recursive: true);
        }
    }

    private static Entry[] PadTo(Entry[] entries, int size)
    {
        var padding = size - Normalize(entries).Length;
        var padded = (Entry[])entries.Clone();
        for (var index = 0; index < padded.Length && padding > 0; index++)
        {
            var entry = padded[index];
            var added = Math.Min(padding, 63 - entry.Name.Length);
            padded[index] = entry with { Name = entry.Name + new string('x', added) };
            padding -= added;
        }

        Assert.Equal(0, padding);
        return padded;
    }

    private static byte[] Normalize(Entry[] entries)
    {
        return [.. Serialize(entries, Indented), (byte)'\n'];
    }

    private static byte[] Serialize(Entry[] entries, JsonSerializerOptions options)
    {
        return JsonSerializer.SerializeToUtf8Bytes(new { schemaVersion = 1, services = entries }, options);
    }

    private sealed record Entry(string Name, string Kind, string Path);
}
