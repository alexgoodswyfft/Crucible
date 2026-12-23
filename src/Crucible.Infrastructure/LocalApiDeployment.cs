namespace Crucible.Infrastructure;

public sealed record LocalApiDeployment(string ImageId, string ContainerId, string ImageName, string Host, int Port);
