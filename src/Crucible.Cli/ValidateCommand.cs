using System.CommandLine;
using Crucible.Core.Workspaces;

namespace Crucible.Cli;

internal static class ValidateCommand
{
    public static Command Create()
    {
        var workspace = new Option<string?>("--workspace")
        {
            Arity = ArgumentArity.ExactlyOne,
            HelpName = "directory",
            Description = "Workspace directory (default: current directory)."
        };
        workspace.Validators.Add(result =>
        {
            if (result.IdentifierTokenCount > 1)
            {
                result.AddError("Option '--workspace' can only be specified once.");
            }
        });

        var command = new Command("validate", "Validate crucible.json without changing files.");
        command.Options.Add(workspace);
        command.SetAction((result, cancellationToken) =>
        {
            var (path, count) = WorkspaceValidator.Validate(result.GetValue(workspace), Directory.GetCurrentDirectory(), cancellationToken);
            var message = FormattableString.Invariant($"Valid workspace: {path} ({count} services)");
            return Console.Out.WriteLineAsync(message.AsMemory(), CancellationToken.None);
        });

        return command;
    }
}
