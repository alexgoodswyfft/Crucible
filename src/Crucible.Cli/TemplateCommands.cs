using System.CommandLine;
using Crucible.Core.Templates;

namespace Crucible.Cli;

internal static class TemplateCommands
{
    public static Command Create()
    {
        var list = new Command("list", "List built-in templates.");
        list.SetAction(_ =>
        {
            Console.Out.Write("ID\tVERSION\tKIND\tREQUIRED INPUTS\tOPTIONAL INPUTS\tDESCRIPTION\n");
            foreach (var template in TemplateCatalog.BuiltIn)
            {
                var required = string.Join(", ", template.RequiredInputs);
                Console.Out.Write($"{template.Id}\t{template.Version}\t{template.Kind}\t{required}\tpath (default: {template.DefaultPath})\t{template.Description}\n");
            }
        });

        var template = new Command("template", "Use template list to discover built-in templates.");
        template.Subcommands.Add(list);
        return template;
    }
}
