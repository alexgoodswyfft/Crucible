using System.Text;
using System.Text.RegularExpressions;
using Crucible.Core.Workspaces;

namespace Crucible.Core.Templates;

internal static partial class TemplateRenderer
{
    private const int MaximumAssetBytes = 65_536;
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static List<RenderedAsset> Render(TemplateDescriptor template, string serviceName, Func<TemplateAsset, Stream> openAsset, CancellationToken cancellationToken)
    {
        var stem = GetServiceStem(serviceName);
        var assets = new List<RenderedAsset>(template.Assets.Length);
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var directories = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var buffer = new byte[MaximumAssetBytes + 1];
        foreach (var asset in template.Assets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var path = Substitute(asset.OutputPath, serviceName, stem);
                ValidateOutputPath(path, files, directories);

                using var stream = openAsset(asset);
                var count = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
                if (count > MaximumAssetBytes || buffer.AsSpan(0, count).StartsWith(Encoding.UTF8.Preamble))
                {
                    throw new InvalidDataException("Asset exceeds the size limit or starts with a byte order mark.");
                }

                var text = StrictUtf8.GetString(buffer, 0, count);
                if (text.Contains('\r') || !text.EndsWith('\n'))
                {
                    throw new InvalidDataException("Asset must use LF line endings and a final newline.");
                }

                assets.Add(new RenderedAsset(path, Substitute(text, serviceName, stem)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or DecoderFallbackException or InvalidDataException)
            {
                throw new WorkspaceException("CRU-INTERNAL", $"{template.Id} asset {asset.Name}", "bundled template asset is invalid or unreadable", "verify the Crucible installation or report the issue.");
            }
        }

        return assets;
    }

    internal static string GetApiProjectPath(string serviceName)
    {
        return Substitute(TemplateCatalog.ApiProjectOutputPath, serviceName, GetServiceStem(serviceName));
    }

    private static string GetServiceStem(string serviceName)
    {
        return $"Service_{serviceName.Replace('-', '_')}";
    }

    private static string Substitute(string text, string name, string stem)
    {
        var rendered = TokenPattern().Replace(text, match => match.Value switch
        {
            "{{ServiceName}}" => name,
            "{{ServiceStem}}" => stem,
            _ => throw new InvalidDataException("Unknown template token.")
        });

        return rendered.Contains("{{", StringComparison.Ordinal) || rendered.Contains("}}", StringComparison.Ordinal)
            ? throw new InvalidDataException("Unresolved template token.")
            : rendered;
    }

    private static void ValidateOutputPath(string path, HashSet<string> files, Dictionary<string, string> directories)
    {
        foreach (var component in path.Split('/'))
        {
            if (component.Length is 0 or > 255 || component.EndsWith('.')
                || !component.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-')
                || ServicePath.IsDeviceName(component.Split('.', 2)[0].ToLowerInvariant()))
            {
                throw new InvalidDataException("Template contains an invalid output path.");
            }
        }

        if (directories.ContainsKey(path) || !files.Add(path))
        {
            throw new InvalidDataException("Template output paths collide.");
        }

        for (var separator = path.LastIndexOf('/'); separator >= 0; separator = path.LastIndexOf('/', separator - 1))
        {
            var parent = path[..separator];
            if (files.Contains(parent))
            {
                throw new InvalidDataException("Template output paths collide.");
            }

            if (!directories.TryAdd(parent, parent) && !string.Equals(directories[parent], parent, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Template output directories use inconsistent casing.");
            }
        }
    }

    [GeneratedRegex(@"\{\{[^{}]*\}\}")]
    private static partial Regex TokenPattern();

    internal sealed record RenderedAsset(string Path, string Content);
}
