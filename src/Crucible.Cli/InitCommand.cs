using System.CommandLine;
using Crucible.Core.Workspaces;

namespace Crucible.Cli;

internal static class InitCommand
{
    public static Command Create(string[] args)
    {
        var directory = new Argument<string?>("directory")
        {
            Arity = ArgumentArity.ZeroOrOne,
            Description = "Existing empty directory (default: current directory)."
        };

        // System.CommandLine can bind an unknown option to a string positional argument.
        var optionsEnd = Array.IndexOf(args, "--");
        directory.Validators.Add(result =>
        {
            if (result.Tokens is [var token] && token.Value.Length > 1 && token.Value.StartsWith('-')
                && (optionsEnd < 0 || Array.IndexOf(args, token.Value) < optionsEnd))
            {
                result.AddError($"Unrecognized option '{token.Value}'.");
            }
        });

        var command = new Command("init", "Initialize an existing empty directory.");
        command.Arguments.Add(directory);
        command.SetAction((result, cancellationToken) =>
        {
            var workspace = WorkspaceInitializer.Initialize(result.GetValue(directory), Directory.GetCurrentDirectory(), cancellationToken);
            return Console.Out.WriteLineAsync($"Initialized workspace: {workspace}".AsMemory(), CancellationToken.None);
        });

        return command;
    }
}
