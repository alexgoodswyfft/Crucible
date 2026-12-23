using System.CommandLine;
using System.CommandLine.Help;
using System.CommandLine.Invocation;
using System.Globalization;
using Crucible.Cli;
using Crucible.Core.Workspaces;

var root = new RootCommand("Scaffold and manage local Crucible services.")
{
    HelpName = "crucible"
};
root.Options.Clear();
root.Options.Add(new HelpOption("--help", "-h"));
root.Options.Add(new VersionOption("--version"));
root.Directives.Clear();

root.Subcommands.Add(InitCommand.Create(args));
root.Subcommands.Add(ValidateCommand.Create());
root.Subcommands.Add(TemplateCommands.Create());
root.Subcommands.Add(PreviewCommand.Create(args));
var (service, createService) = ServiceCommands.Create(args);
root.Subcommands.Add(service);

if (args.Length > 0 && args[0].StartsWith('[') && args[0].EndsWith(']'))
{
    await Console.Error.WriteLineAsync("Bracket directives are unsupported.");
    await Console.Error.WriteLineAsync("Usage: crucible <command> [options]");
    return 2;
}

var result = root.Parse(args, new ParserConfiguration
{
    EnablePosixBundling = false,
    ResponseFileTokenReplacer = null
});

if (result.Action is ParseErrorAction)
{
    _ = await InvokeAsync(new InvocationConfiguration { Output = Console.Error, Error = Console.Error });
    return 2;
}

try
{
    return await InvokeAsync(new InvocationConfiguration
    {
        EnableDefaultExceptionHandler = false,
        ProcessTerminationTimeout = TimeSpan.FromSeconds(5)
    });
}
catch (WorkspaceException ex)
{
    await Console.Error.WriteLineAsync($"error {ex.Code}: {ex.Location}: {ex.Message}; {ex.Action}");
    return ex.Code == "CRU-CANCELLED" ? 130 : 1;
}
catch (OperationCanceledException)
{
    await Console.Error.WriteLineAsync("error CRU-CANCELLED: Crucible: operation cancelled; retry when ready.");
    return 130;
}
catch (Exception)
{
    await Console.Error.WriteLineAsync("error CRU-INTERNAL: Crucible: unexpected command failure; retry or report the issue.");
    return 1;
}

async Task<int> InvokeAsync(InvocationConfiguration configuration)
{
    if (result.CommandResult.Command != createService || result.Action is not (HelpAction or ParseErrorAction))
    {
        return await result.InvokeAsync(configuration);
    }

    // System.CommandLine 3.0.1 keeps its help layout internal. Preserve the library's
    // help and error actions and add the required option to the leaf command synopsis.
    using var help = new StringWriter(CultureInfo.InvariantCulture);
    var output = configuration.Output;
    configuration.Output = help;
    if (result.Action is ParseErrorAction)
    {
        configuration.Error = help;
    }

    var exitCode = await result.InvokeAsync(configuration);
    var text = help.ToString();
    var synopsis = $"{Environment.NewLine}  crucible service create <name>";
    var index = text.LastIndexOf($"{synopsis} ", StringComparison.Ordinal);
    if (index >= 0)
    {
        text = text.Insert(index + synopsis.Length, " --template <id>");
    }

    await output.WriteAsync(text);
    return exitCode;
}
