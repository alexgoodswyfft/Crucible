namespace Crucible.Core.Workspaces;

public sealed record LocalApiPlan(string Stack, string DeploymentId, string Context, string Engine,
    PreviewResource Image, PreviewResource Container, string LoopbackAddress, int ContainerPort);
