using Pulumi;
using Pulumi.Automation;
using Pulumi.Docker;
using Pulumi.Docker.Inputs;

namespace Crucible.Infrastructure;

internal static class LocalDockerApiProgram
{
    public const string ProviderVersion = "5.3.0";
    public const string StackLabel = "io.crucible.stack";
    public const string DeploymentLabel = "io.crucible.deployment";
    public const string Loopback = "127.0.0.1";
    public const int ApiPort = 8080;
    public const string ProviderName = "local-docker";
    public const string ImageType = "docker:index/image:Image";
    public const string ContainerType = "docker:index/container:Container";

    public static PulumiFn Create(string endpoint, string buildDirectory, LocalDeploymentTarget target) =>
        PulumiFn.Create(() => DefineProgram(endpoint, buildDirectory, target));

    public static async Task RequirePluginAsync(WorkspaceStack stack, CancellationToken cancellationToken)
    {
        var plugins = await stack.Workspace.ListPluginsAsync(cancellationToken).ConfigureAwait(false);
        if (!plugins.Any(plugin => plugin.Kind == PluginKind.Resource && plugin.Name == "docker" && plugin.Version == ProviderVersion))
        {
            throw new LocalStackException($"Docker resource plugin {ProviderVersion} is required. Install it in Crucible's private Pulumi home and retry.");
        }
    }

    private static void DefineProgram(string endpoint, string buildDirectory, LocalDeploymentTarget target)
    {
        var provider = new Provider(ProviderName, new ProviderArgs { Host = endpoint },
            new CustomResourceOptions { Version = ProviderVersion });
        var image = new Image(PreviewActions.ImageName, new ImageArgs
        {
            ImageName = target.ImageName,
            Build = new DockerBuildArgs
            {
                Context = buildDirectory,
                Dockerfile = Path.Combine(buildDirectory, "Dockerfile"),
                Args =
                {
                    ["CRUCIBLE_STACK"] = target.Stack,
                    ["CRUCIBLE_DEPLOYMENT"] = target.Id
                }
            },
            BuildOnPreview = false,
            SkipPush = true
        }, new CustomResourceOptions { Provider = provider });

        _ = new Container(PreviewActions.ContainerName, new ContainerArgs
        {
            Name = target.ContainerName,
            Image = image.RepoDigest,
            Labels =
            {
                new ContainerLabelArgs { Label = StackLabel, Value = target.Stack },
                new ContainerLabelArgs { Label = DeploymentLabel, Value = target.Id }
            },
            Ports = { new ContainerPortArgs { Internal = ApiPort, Ip = Loopback, Protocol = "tcp" } },
            RemoveVolumes = false
        }, new CustomResourceOptions { Provider = provider });
    }
}
