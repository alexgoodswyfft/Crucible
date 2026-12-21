using System.Text.Json;

namespace Crucible.Core.Workspaces;

public static class WorkspaceValidator
{
    public static (string WorkspacePath, int ServiceCount) Validate(string? directory, string invocationDirectory, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var workspace = WorkspaceDirectory.Resolve(directory, invocationDirectory);
        var services = ReadValidatedServices(workspace, WorkspaceManifestFile.Read(workspace), cancellationToken);
        return (workspace, services.Length);
    }

    internal static Service[] ReadValidatedServices(string workspace, ReadOnlyMemory<byte> input, CancellationToken cancellationToken)
    {
        var services = ReadServices(input);
        var declaredPaths = new ServicePath.Declarations();
        var paths = ValidateDeclarations(workspace, services, declaredPaths);
        VerifyDirectories(workspace, paths, declaredPaths, cancellationToken);
        return services;
    }

    internal static void VerifyDirectories(string workspace, ReadOnlySpan<ServicePath> paths, ServicePath.Declarations declaredPaths, CancellationToken cancellationToken)
    {
        for (var index = 0; index < paths.Length; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            declaredPaths.VerifyDirectory(paths[index], workspace, ServiceField(index, "path"));
        }
    }

    internal static Service[] ReadServices(ReadOnlyMemory<byte> input)
    {
        using var document = WorkspaceManifestJson.Parse(input);
        return ReadServices(document.RootElement);
    }

    private static Service[] ReadServices(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw Schema("$", "expected a JSON object", "use an object with schemaVersion and services fields.");
        }

        ValidateVersion(root);
        RejectUnknownFields(root, "$", "schemaVersion", "services");
        var entries = RequiredField(root, "$", "services", JsonValueKind.Array, "an array");
        var services = new Service[entries.GetArrayLength()];
        var index = 0;
        foreach (var entry in entries.EnumerateArray())
        {
            var field = ServiceField(index);
            if (entry.ValueKind != JsonValueKind.Object)
            {
                throw Schema(field, "expected a service object", "use an object with name, kind and path fields.");
            }

            RejectUnknownFields(entry, field, "name", "kind", "path");
            var name = RequiredField(entry, field, "name", JsonValueKind.String, "a string").GetString()!;
            var kind = RequiredField(entry, field, "kind", JsonValueKind.String, "a string").GetString();
            var path = RequiredField(entry, field, "path", JsonValueKind.String, "a string").GetString()!;
            if (kind != "api")
            {
                throw Schema(ServiceField(index, "kind"), "unsupported service kind", "use the string \"api\".");
            }

            services[index++] = new Service(name, path);
        }

        return services;
    }

    private static void ValidateVersion(JsonElement root)
    {
        const string field = "$.schemaVersion";
        var token = RequiredField(root, "$", "schemaVersion", JsonValueKind.Number, "an integer").GetRawText();
        if (token.AsSpan().IndexOfAny('.', 'e', 'E') >= 0)
        {
            throw Schema(field, "expected an integer literal", "use the number 1 without a decimal point or exponent.");
        }

        if (token != "1")
        {
            // Avoid copying arbitrarily long tokens into the diagnostic.
            var reason = token.Length <= 24 ? $"unsupported version {token}" : "unsupported schema version";
            throw new WorkspaceException("CRU-VERSION", WorkspaceDirectory.ManifestLocation(field), reason, "use version 1 or a compatible Crucible version.");
        }
    }

    private static JsonElement RequiredField(JsonElement element, string parent, string name, JsonValueKind expected, string expectedType)
    {
        var field = $"{parent}.{name}";
        if (!element.TryGetProperty(name, out var value))
        {
            throw Schema(field, "required field is missing", $"add {name} as {expectedType}.");
        }

        if (value.ValueKind != expected)
        {
            throw Schema(field, $"expected {expectedType}", $"set {name} to {expectedType}.");
        }

        return value;
    }

    private static void RejectUnknownFields(JsonElement element, string parent, params string[] allowedFields)
    {
        foreach (var property in element.EnumerateObject())
        {
            var name = property.Name;
            if (!allowedFields.Contains(name, StringComparer.Ordinal))
            {
                var field = name.Length > 0 && (char.IsAsciiLetter(name[0]) || name[0] == '_')
                    && name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_')
                    ? $"{parent}.{name}"
                    : $"{parent}[{JsonSerializer.Serialize(name)}]";
                throw Schema(field, "unknown field", $"use only {string.Join(", ", allowedFields)}.");
            }
        }
    }

    internal static ServicePath[] ValidateDeclarations(string workspace, Service[] services, ServicePath.Declarations declaredPaths)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        var paths = new ServicePath[services.Length];
        for (var index = 0; index < services.Length; index++)
        {
            var service = services[index];
            var identity = WorkspaceDirectory.ManifestLocation(ServiceField(index, "name"));
            if (!ServicePath.IsPortableComponent(service.Name))
            {
                throw new WorkspaceException("CRU-IDENTITY", identity, "invalid service name", "use 1–63 lowercase ASCII letters, digits or internal hyphens, starting with a letter, and avoid Windows device names.");
            }

            if (!names.Add(service.Name))
            {
                throw new WorkspaceException("CRU-IDENTITY", identity, "duplicate service name", "choose a unique name.");
            }

            var location = ServiceField(index, "path");
            paths[index] = ServicePath.Resolve(workspace, service.Path, location);
            if (!declaredPaths.Add(paths[index]))
            {
                throw new WorkspaceException("CRU-PATH", WorkspaceDirectory.ManifestLocation(location), "service path overlaps another registered path", "choose a directory distinct from all registered directories and their parents and children.");
            }
        }

        return paths;
    }

    internal static string ServiceField(int index, string? field = null)
    {
        var entry = FormattableString.Invariant($"$.services[{index}]");
        return field is null ? entry : $"{entry}.{field}";
    }

    private static WorkspaceException Schema(string field, string reason, string action)
    {
        return new WorkspaceException("CRU-SCHEMA", WorkspaceDirectory.ManifestLocation(field), reason, action);
    }

    internal sealed record Service(string Name, string Path);
}
