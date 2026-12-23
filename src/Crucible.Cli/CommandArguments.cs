using System.CommandLine;

namespace Crucible.Cli;

internal static class CommandArguments
{
    public static Argument<string> ServiceName(string[] args)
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

        return name;
    }

    public static Option<string> Workspace() =>
        SingleOption("--workspace", "directory", "Workspace directory (default: current directory).");

    public static Option<string> SingleOption(string name, string helpName, string description)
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
