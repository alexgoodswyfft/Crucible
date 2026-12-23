using System.CommandLine;
using Crucible.Core.Workspaces;
using Crucible.Infrastructure;

namespace Crucible.Cli;

internal static class PreviewCommand
{
    public static Command Create(string[] args)
    {
        var name = CommandArguments.ServiceName(args);
        var workspace = CommandArguments.Workspace();
        var preview = new Command("preview", "Preview a fresh local API deployment.");
        preview.Arguments.Add(name);
        preview.Options.Add(workspace);
        preview.SetAction(async (result, cancellationToken) =>
        {
            try
            {
                var (directory, service, plan) = await ApiPreview.RunAsync(new LocalDockerApiPreview(),
                    result.GetRequiredValue(name), result.GetValue(workspace), Directory.GetCurrentDirectory(), cancellationToken);
                await Console.Out.WriteLineAsync($"""
                    Workspace: {directory}
                    Service: {service}
                    Owner: stack {plan.Stack}, deployment {plan.DeploymentId}
                    Target: local Docker context {plan.Context}, engine {plan.Engine}
                    Image: {plan.Image.Action} {plan.Image.Name}
                    Container: {plan.Container.Action} {plan.Container.Name}
                    Binding: {plan.LoopbackAddress} on a Docker-assigned host port to container port {plan.ContainerPort}
                    Build: deferred until deploy. Preview does not establish build success or API reachability.
                    """);
                return 0;
            }
            catch (LocalStackException ex)
            {
                await Console.Error.WriteLineAsync($"error CRU-PREVIEW: {ex.Message}");
                return 1;
            }
        });

        return preview;
    }
}
