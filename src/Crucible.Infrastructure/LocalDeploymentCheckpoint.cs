using System.Text.Json;

namespace Crucible.Infrastructure;

internal static class LocalDeploymentCheckpoint
{
    private const string StackType = "pulumi:pulumi:Stack";
    private const string ProviderType = "pulumi:providers:docker";

    public static async Task<JsonDocument> ReadAsync(LocalStackPaths paths, CancellationToken cancellationToken)
    {
        LocalStackPaths.RequireOrdinaryFile(paths.Checkpoint);
        await using var stream = File.OpenRead(paths.Checkpoint);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public static void RequireFresh(JsonElement state, string stackName)
    {
        var resources = ReadResources(state, stackName);
        if (resources.Length > 1 || resources.Any(resource => String(resource, "type") != StackType))
        {
            throw new LocalStackException("A fresh deployment is required. Destroy the existing deployment or investigate incomplete local state before retrying.");
        }
    }

    // The checkpoint is Pulumi's ownership record. Accept only the exact graph written by the pinned program.
    public static (LocalDeploymentOwnership Ownership, bool RequiresDestroy) ReadOwnership(JsonElement state,
        string stackName, string endpoint, LocalDeploymentTarget target)
    {
        var resources = ReadResources(state, stackName);
        var prefix = $"urn:pulumi:{target.Stack}::{LocalAutomationStacks.Project}::";
        var providerUrn = $"{prefix}{ProviderType}::{LocalDockerApiProgram.ProviderName}";
        var provider = Find(resources, ProviderType, providerUrn);
        var image = Find(resources, LocalDockerApiProgram.ImageType, $"{prefix}{LocalDockerApiProgram.ImageType}::{PreviewActions.ImageName}");
        var container = Find(resources, LocalDockerApiProgram.ContainerType, $"{prefix}{LocalDockerApiProgram.ContainerType}::{PreviewActions.ContainerName}");
        var root = Find(resources, StackType, $"{prefix}{StackType}::{LocalAutomationStacks.Project}-{target.Stack}");
        var recognized = new[] { root, provider, image, container }.Count(resource => resource.HasValue);
        var providerId = String(provider, "id");
        var providerReference = $"{providerUrn}::{providerId}";
        var imageId = String(Get(image, "outputs"), "repoDigest");
        var containerId = String(container, "id");

        if (recognized != resources.Length || resources.Any(IsUncertain) ||
            (provider.HasValue && (string.IsNullOrEmpty(providerId) || String(Get(provider, "inputs"), "host") != endpoint)) ||
            (image.HasValue && (!provider.HasValue || String(image, "provider") != providerReference ||
                String(image, "id") != target.ImageName || !LocalDeploymentOwnership.IsImageId(imageId))) ||
            (container.HasValue && (!provider.HasValue || String(container, "provider") != providerReference ||
                String(Get(container, "inputs"), "name") != target.ContainerName ||
                !LocalDeploymentOwnership.IsContainerId(containerId) ||
                !LocalDeploymentOwnership.IsImageId(String(Get(container, "inputs"), "image")) ||
                (image.HasValue && String(Get(container, "inputs"), "image") != imageId))))
        {
            throw Uncertain();
        }

        return (new LocalDeploymentOwnership(target.Id, imageId, containerId), provider.HasValue || image.HasValue || container.HasValue);
    }

    private static JsonElement[] ReadResources(JsonElement state, string stackName)
    {
        var checkpoint = Get(state, "checkpoint");
        var latest = Get(checkpoint, "latest");
        var version = Get(state, "version");
        var pending = Get(latest, "pending_operations");
        var resources = Get(latest, "resources");
        if (version is not { ValueKind: JsonValueKind.Number } schema || !schema.TryGetInt32(out var number) || number != 3 ||
            String(checkpoint, "stack") != stackName || Get(latest, "manifest") is not { ValueKind: JsonValueKind.Object } ||
            (pending.HasValue && (pending.Value.ValueKind != JsonValueKind.Array || pending.Value.GetArrayLength() != 0)) ||
            (resources.HasValue && resources.Value.ValueKind != JsonValueKind.Array))
        {
            throw Uncertain();
        }

        return resources?.EnumerateArray().ToArray() ?? [];
    }

    private static bool IsUncertain(JsonElement resource) => resource.ValueKind != JsonValueKind.Object ||
        Get(resource, "delete") is { ValueKind: not JsonValueKind.False } ||
        Get(resource, "external") is { ValueKind: not JsonValueKind.False } ||
        Get(resource, "pendingReplacement") is { ValueKind: not JsonValueKind.False };

    private static JsonElement? Find(JsonElement[] resources, string type, string urn)
    {
        var matches = resources.Where(resource => String(resource, "type") == type).ToArray();
        if (matches.Length > 1 || (matches is [var match] && String(match, "urn") != urn))
        {
            throw Uncertain();
        }

        return matches is [var single] ? single : null;
    }

    internal static JsonElement? Get(JsonElement? parent, string key) =>
        parent is { ValueKind: JsonValueKind.Object } value && value.TryGetProperty(key, out var property) ? property : null;

    internal static string? String(JsonElement? parent, string key) =>
        Get(parent, key) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;

    private static LocalStackException Uncertain() =>
        new("The Pulumi checkpoint contains unsupported or incomplete ownership evidence. Inspect the original stack and Docker resources before retrying.");
}
