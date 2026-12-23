using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using Crucible.Core.Workspaces;

namespace Crucible.Infrastructure;

public sealed class LocalApiBuildContext : IDisposable
{
    private const string SdkVersion = "10.0.116";
    private const string Recipe = "Crucible.Infrastructure.Docker.v1.Dockerfile";
    private static readonly string[] ServiceSettings =
        [".editorconfig", "global.json", "Directory.Build.props", "Directory.Packages.props", "NuGet.Config"];
    private static readonly XElement PublicNuGetConfiguration = XElement.Parse("""
        <configuration>
          <packageSources><clear /><add key="nuget.org" value="https://api.nuget.org/v3/index.json" /></packageSources>
        </configuration>
        """);
    private bool _disposed;

    private LocalApiBuildContext(string directoryPath) => this.DirectoryPath = directoryPath;

    // Keep this context alive until the consumer has stopped reading it.
    public string DirectoryPath { get; }

    public static Task<LocalApiBuildContext> StageAsync(string workspace, string service, CancellationToken cancellationToken = default) =>
        StageAsync(workspace, service, Path.GetTempPath(), cancellationToken);

    internal static async Task<LocalApiBuildContext> StageAsync(string workspace, string service, string temporaryDirectory, CancellationToken cancellationToken)
    {
        var target = ApiServiceResolver.Resolve(service, workspace, Directory.GetCurrentDirectory(), cancellationToken);
        var tempRoot = LocalStackPaths.Resolve(temporaryDirectory, true);
        var workspaceRoot = LocalStackPaths.Resolve(target.WorkspacePath, true);
        if (LocalStackPaths.IsWithin(tempRoot, workspaceRoot))
        {
            throw new LocalStackException("The temporary directory is inside the workspace. Select a temporary directory outside the workspace.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var context = new LocalApiBuildContext(Path.Combine(tempRoot, "crucible-build-" + Guid.NewGuid().ToString("N")));
        try
        {
            LocalStackPaths.CreatePrivateDirectory(context.DirectoryPath);
            await StageFilesAsync(context.DirectoryPath, target.ServicePath, target.ProjectPath, cancellationToken).ConfigureAwait(false);
            return context;
        }
        catch (Exception stagingError)
        {
            context.DisposeAfterStagingFailure(stagingError);
            throw;
        }
    }

    internal void DisposeAfterStagingFailure(Exception stagingError)
    {
        try
        {
            this.Dispose();
        }
        catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException)
        {
            var message = $"Could not remove the staging directory '{this.DirectoryPath}'. Close any open handles and remove the remaining files.";
            var errors = new AggregateException(message, stagingError, cleanupError);
            if (stagingError is OperationCanceledException cancellation)
            {
                throw new OperationCanceledException($"Staging was canceled. {message}", errors, cancellation.CancellationToken);
            }

            throw errors;
        }
    }

    public void Dispose()
    {
        if (this._disposed)
        {
            return;
        }

        try
        {
            Directory.Delete(this.DirectoryPath, recursive: true);
        }
        catch (DirectoryNotFoundException)
        {
            // A previously disposed context has no files left to remove.
        }

        this._disposed = true;
    }

    private static async Task StageFilesAsync(string destination, string service, string project, CancellationToken cancellationToken)
    {
        foreach (var name in ServiceSettings)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var file = new DirectoryInfo(service).EnumerateFileSystemInfos()
                .FirstOrDefault(entry => entry.Name.Equals(name, StringComparison.Ordinal));
            if (file is null)
            {
                throw InvalidInput(name, "restore the service-root file with its original spelling.");
            }

            await CopyAsync(file, service, destination, cancellationToken).ConfigureAwait(false);
        }

        await ValidateSettingsAsync(destination, cancellationToken).ConfigureAwait(false);
        await CopyAsync(new FileInfo(project), service, destination, cancellationToken).ConfigureAwait(false);
        var source = new DirectoryInfo(Path.GetDirectoryName(project)!);
        var copied = 0;
        foreach (var file in SourceFiles(source, cancellationToken))
        {
            await CopyAsync(file, service, destination, cancellationToken).ConfigureAwait(false);
            copied++;
        }

        if (copied == 0)
        {
            throw InvalidInput(Path.GetRelativePath(service, source.FullName), "restore the API's C# source.");
        }

        using var template = typeof(LocalApiBuildContext).Assembly.GetManifestResourceStream(Recipe)
            ?? throw new InvalidOperationException("The managed Dockerfile resource is missing.");
        using var reader = new StreamReader(template);
        var recipe = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        var projectPath = Path.GetRelativePath(service, project).Replace(Path.DirectorySeparatorChar, '/');
        var dockerfile = recipe.Replace("{{ProjectPath}}", projectPath, StringComparison.Ordinal)
            .Replace("{{AssemblyName}}", Path.GetFileNameWithoutExtension(project), StringComparison.Ordinal);
        await File.WriteAllTextAsync(Path.Combine(destination, "Dockerfile"), dockerfile, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
    }

    private static IEnumerable<FileSystemInfo> SourceFiles(DirectoryInfo root, CancellationToken cancellationToken)
    {
        foreach (var entry in root.EnumerateFileSystemInfos())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (entry.Name.StartsWith('.') || entry.Attributes.HasFlag(FileAttributes.Hidden) ||
                entry.Name.Equals("bin", StringComparison.OrdinalIgnoreCase) || entry.Name.Equals("obj", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (entry is DirectoryInfo directory)
            {
                if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    throw InvalidInput(entry.Name, "replace the linked API source directory with ordinary files.");
                }

                foreach (var child in SourceFiles(directory, cancellationToken))
                {
                    yield return child;
                }
            }
            else if (entry.Extension.Equals(".cs", StringComparison.OrdinalIgnoreCase))
            {
                yield return entry;
            }
        }
    }

    private static async Task CopyAsync(FileSystemInfo file, string service, string destination, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var relative = Path.GetRelativePath(service, file.FullName);
        try
        {
            if ((file.Attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint | FileAttributes.Device)) != 0 ||
                !BuildInputFile.IsOrdinary(file.FullName))
            {
                throw InvalidInput(relative, "replace the linked or unsupported entry with an ordinary file.");
            }

            await using var input = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81920, useAsync: true);
            if (!BuildInputFile.IsOrdinary(input))
            {
                throw InvalidInput(relative, "replace the unsupported entry with an ordinary file.");
            }

            var outputPath = Path.Combine(destination, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            await using var output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 81920, useAsync: true);
            await input.CopyToAsync(output, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw InvalidInput(relative, "check that the input is an accessible ordinary file.");
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            throw InvalidInput(relative, "the host cannot verify ordinary files. Use a supported local filesystem and host.");
        }
    }

    private static async Task ValidateSettingsAsync(string directory, CancellationToken cancellationToken)
    {
        await using var sdk = File.OpenRead(Path.Combine(directory, "global.json"));
        try
        {
            using var document = await JsonDocument.ParseAsync(sdk, new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip,
                AllowDuplicateProperties = false
            }, cancellationToken).ConfigureAwait(false);
            var settings = document.RootElement.GetProperty("sdk");
            if (settings.GetProperty("version").GetString() != SdkVersion ||
                !string.Equals(settings.GetProperty("rollForward").GetString(), "disable", StringComparison.OrdinalIgnoreCase) ||
                settings.GetProperty("allowPrerelease").GetBoolean() ||
                settings.EnumerateObject().Count() != 3)
            {
                throw InvalidSdk();
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw InvalidSdk();
        }

        using var restore = XmlReader.Create(Path.Combine(directory, "NuGet.Config"), new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            IgnoreWhitespace = true
        });
        try
        {
            var config = XDocument.Load(restore);
            if (!XNode.DeepEquals(config.Root, PublicNuGetConfiguration) ||
                config.Nodes().Any(node => node is not XElement))
            {
                throw InvalidNuGet();
            }
        }
        catch (XmlException)
        {
            throw InvalidNuGet();
        }
    }

    private static LocalStackException InvalidSdk() =>
        InvalidInput("global.json", $"use the scaffolded SDK {SdkVersion} with roll-forward and prereleases disabled.");

    private static LocalStackException InvalidNuGet() =>
        InvalidInput("NuGet.Config", "use the scaffolded public NuGet.org configuration without credentials or custom feeds.");

    private static LocalStackException InvalidInput(string path, string guidance) =>
        new($"Cannot stage build input '{path}': {guidance}");
}
