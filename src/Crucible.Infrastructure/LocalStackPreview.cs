namespace Crucible.Infrastructure;

public sealed record LocalStackPreview(string StackName, string BackendPath, string DockerEngineId, string PulumiVersion);
