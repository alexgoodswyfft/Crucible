using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Crucible.Infrastructure;

internal static class LocalDockerTarget
{
    public static async Task<(string Context, string Endpoint)> ResolveAsync(CancellationToken cancellationToken)
    {
        foreach (var variable in new[] { "DOCKER_HOST", "DOCKER_TLS", "DOCKER_TLS_VERIFY", "DOCKER_CERT_PATH",
                     "BUILDX_BUILDER", "BUILDX_CONFIG", "BUILDKIT_HOST", "DOCKER_API_VERSION", "DOCKER_CA_MATERIAL",
                     "DOCKER_CERT_MATERIAL", "DOCKER_KEY_MATERIAL" })
        {
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(variable)))
            {
                throw new LocalStackException($"Unsupported Docker target override {variable}. Select an unambiguous local Docker context and its default builder.");
            }
        }

        var context = await LocalTool.ReadAsync("docker", ["context", "show"], cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(context) || context.StartsWith('-') || context.Any(char.IsWhiteSpace))
        {
            throw new LocalStackException("The Docker context selection is ambiguous.");
        }

        var endpoint = await LocalTool.ReadAsync("docker",
            ["context", "inspect", "--format", "{{.Endpoints.docker.Host}}", "--", context], cancellationToken).ConfigureAwait(false);
        if (!IsLocalEndpoint(endpoint))
        {
            throw new LocalStackException("The selected Docker context does not use a local Unix socket or Windows named pipe.");
        }

        // Buildx inspect may query the daemon and update its local store. Reject custom
        // selections from the user's store before inspecting only the context-backed builder.
        var config = Environment.GetEnvironmentVariable("DOCKER_CONFIG");
        if (string.IsNullOrEmpty(config))
        {
            config = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".docker");
        }

        if (!Path.IsPathFullyQualified(config))
        {
            throw new LocalStackException("DOCKER_CONFIG must identify an absolute directory.");
        }

        var selectionKey = context == "default" ? endpoint : context;
        await CheckBuilderSelectionAsync(Path.Combine(config, "buildx"), selectionKey, cancellationToken).ConfigureAwait(false);
        var version = await LocalTool.ReadAsync("docker", ["buildx", "version"], cancellationToken).ConfigureAwait(false);
        if (!version.StartsWith("github.com/docker/buildx v0.39.0 ", StringComparison.Ordinal))
        {
            throw new LocalStackException("Docker Buildx 0.39.0 is required to verify the configured builder.");
        }

        return (context, endpoint);
    }

    public static async Task<string> VerifyDaemonAsync(string context, string endpoint, string privateBuildxConfig,
        CancellationToken cancellationToken)
    {
        var builder = await LocalTool.ReadAsync("docker", ["--context", context, "buildx", "inspect", context, "--timeout", "5s"],
            cancellationToken, environment: new Dictionary<string, string> { ["BUILDX_CONFIG"] = privateBuildxConfig }).ConfigureAwait(false);

        var lines = builder.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var endpoints = lines.Where(line => line.StartsWith("Endpoint:", StringComparison.Ordinal)).ToArray();
        if (endpoints.Length != 1 ||
            !lines.Any(line => HasValue(line, "Driver:", "docker")) ||
            lines.Any(line => line.StartsWith("Error:", StringComparison.Ordinal)) ||
            !lines.Any(line => HasValue(line, "Status:", "running")))
        {
            throw new LocalStackException("The Docker builder does not identify one running local Docker engine.");
        }

        var builderEndpoint = endpoints[0]["Endpoint:".Length..].Trim();
        if (!builderEndpoint.Equals(context, StringComparison.Ordinal) && !builderEndpoint.Equals(endpoint, StringComparison.Ordinal))
        {
            throw new LocalStackException("The Docker builder does not use the endpoint of the selected local context.");
        }

        var observed = await LocalTool.ReadAsync("docker", ["--context", context, "info", "--format", "{{.ID}}"],
            cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(observed) || observed.Length > 128 ||
            observed.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch is not '-' and not ':'))
        {
            throw new LocalStackException("Docker did not report a usable engine identity.");
        }

        return observed;
    }

    private static bool HasValue(string line, string prefix, string value) =>
        line.StartsWith(prefix, StringComparison.Ordinal) && line[prefix.Length..].Trim().Equals(value, StringComparison.Ordinal);

    private static bool IsLocalEndpoint(string endpoint)
    {
        if (OperatingSystem.IsWindows())
        {
            const string prefix = "npipe:////./pipe/";
            return endpoint.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                endpoint[prefix.Length..].Length > 0 &&
                endpoint[prefix.Length..].All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '_' or '-' or '.');
        }

        return endpoint.StartsWith("unix:///", StringComparison.Ordinal) && endpoint.Length > "unix:///".Length;
    }

    private static async Task CheckBuilderSelectionAsync(string root, string selectionKey, CancellationToken cancellationToken)
    {
        var currentPath = Path.Combine(root, "current");
        if (LocalStackPaths.TryGetAttributes(currentPath) is not null)
        {
            using var current = JsonDocument.Parse(await File.ReadAllTextAsync(currentPath, cancellationToken).ConfigureAwait(false));
            var selected = current.RootElement;
            if (selected.ValueKind != JsonValueKind.Object ||
                !selected.TryGetProperty("Name", out var name) || name.ValueKind != JsonValueKind.String ||
                !selected.TryGetProperty("Global", out var global) || global.ValueKind is not (JsonValueKind.True or JsonValueKind.False) ||
                !selected.TryGetProperty("Key", out var key) || key.ValueKind != JsonValueKind.String)
            {
                throw new LocalStackException("The current Docker builder selection could not be verified.");
            }

            if (name.GetString() is { Length: > 0 } && (global.GetBoolean() || key.GetString() == selectionKey))
            {
                throw new LocalStackException("A custom Docker builder is selected. Use the selected local context's default Docker builder.");
            }
        }

        // Buildx keys the per-context default by the first 20 hexadecimal characters of SHA-256.
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(selectionKey)))[..20];
        if (LocalStackPaths.TryGetAttributes(Path.Combine(root, "defaults", hash)) is not null)
        {
            throw new LocalStackException("A custom Docker builder is configured for the selected context.");
        }
    }
}
