using System.CommandLine;
using Crucible.Core.Workspaces;

namespace Crucible.Cli;

internal static class ServiceCommands
{
    public static (Command Service, Command Create) Create(string[] args)
    {
        var name = new Argument<string>("name")
        {
            Arity = ArgumentArity.ExactlyOne,
            Description = "Lowercase portable service name."
        };
        var optionsEnd = Array.IndexOf(args, "--");
        name.Validators.Add(result =>
        {
            // Unknown options can otherwise bind as a string positional argument.
            if (result.Tokens is [var token] && token.Value.Length > 1 && token.Value.StartsWith('-')
                && (optionsEnd < 0 || Array.LastIndexOf(args, token.Value) < optionsEnd))
            {
                result.AddError($"Unrecognized option '{token.Value}'.");
            }
        });

        var template = Option("--template", "id", "Built-in template ID.");
        template.Required = true;
        var path = Option("--path", "relative-path", "Service directory (default: services/<name>).");
        var workspace = Option("--workspace", "directory", "Workspace directory (default: current directory).");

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

    private static Option<string> Option(string name, string helpName, string description)
    {
        var option = new Option<string>(name)
        {
            Arity = ArgumentArity.ExactlyOne,
            HelpName = helpName,
            Description = description
        };
        option.Validators.Add(result =>
        {
            if (result.IdentifierTokenCount > 1)
            {
                result.AddError($"Option '{name}' can only be specified once.");
            }
        });

        return option;
    }
}
