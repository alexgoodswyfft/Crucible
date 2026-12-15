using System.CommandLine;
using System.CommandLine.Help;
using System.CommandLine.Invocation;
using Crucible.Cli;

var root = new RootCommand("Scaffold and manage local Crucible services.")
{
    HelpName = "crucible"
};
root.Options.Clear();
root.Options.Add(new HelpOption("--help", "-h"));
root.Options.Add(new VersionOption("--version"));
root.Directives.Clear();

root.Subcommands.Add(TemplateCommands.Create());

if (args.Length > 0 && args[0].StartsWith('[') && args[0].EndsWith(']'))
{
    Console.Error.WriteLine("Bracket directives are unsupported.");
    Console.Error.WriteLine("Usage: crucible <command> [options]");
    return 2;
}

var result = root.Parse(args, new ParserConfiguration
{
    EnablePosixBundling = false,
    ResponseFileTokenReplacer = null
});

if (result.Action is ParseErrorAction)
{
    _ = result.Invoke(new InvocationConfiguration { Output = Console.Error, Error = Console.Error });
    return 2;
}

return result.Invoke();
