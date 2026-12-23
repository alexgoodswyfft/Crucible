using System.CommandLine;
using Crucible.Core.Workspaces;

namespace Crucible.Cli;

internal static class ServiceCommands
{
    public static (Command Service, Command Create) Create(string[] args)
    {
        var name = CommandArguments.ServiceName(args);
        var template = CommandArguments.SingleOption("--template", "id", "Built-in template ID.");
        template.Required = true;
        var path = CommandArguments.SingleOption("--path", "relative-path", "Service directory (default: services/<name>).");
        var workspace = CommandArguments.Workspace();

        var create = new Command("create", "Create and register a service.");
        create.Arguments.Add(name);
        create.Options.Add(template);
        create.Options.Add(path);
        create.Options.Add(workspace);

        create.SetAction(async (result, cancellationToken) =>
        {
            var serviceName = result.GetRequiredValue(name);
            var (relativePath, retainedPaths) = ServiceCreator.Create(
                serviceName, result.GetRequiredValue(template), result.GetValue(path),
                result.GetValue(workspace), Directory.GetCurrentDirectory(), cancellationToken);
            await Console.Out.WriteLineAsync($"Created service: {serviceName} ({relativePath})");
            if (retainedPaths.Count > 0)
            {
                await Console.Error.WriteLineAsync($"warning CRU-IO: service registered; inspect retained paths: {string.Join(", ", retainedPaths)}.");
            }
        });

        var service = new Command("service", "Use service create <name> to create and register a service.");
        service.Subcommands.Add(create);
        return (service, create);
    }
}
