#:project ../src/Crucible.Infrastructure/Crucible.Infrastructure.csproj
#:property PublishAot=false

using System.Text.Json;
using Crucible.Core.Workspaces;
using Crucible.Infrastructure;

internal static class LocalStackProbe
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length is not (3 or 4) || args[0] is not ("create" or "reopen"))
        {
            await Console.Error.WriteLineAsync("Usage: LocalStackProbe.cs <create|reopen> <workspace> <service> [absolute passphrase file]");
            return 2;
        }

        try
        {
            var file = args.Length == 4 ? args[3] : null;
            var result = args[0] == "create"
                ? await LocalAutomationStacks.CreateAndPreviewAsync(args[1], args[2], file)
                : await LocalAutomationStacks.ReopenAndPreviewAsync(args[1], args[2], file);
            await Console.Out.WriteLineAsync(JsonSerializer.Serialize(result));
            return 0;
        }
        catch (Exception ex) when (ex is LocalStackException or WorkspaceException)
        {
            await Console.Error.WriteLineAsync(ex.Message);
            return 1;
        }
    }
}
