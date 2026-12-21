using System.Collections.Immutable;

namespace Crucible.Core.Templates;

public static class TemplateCatalog
{
    internal const string ApiProjectOutputPath = "src/{{ServiceStem}}.Api/{{ServiceStem}}.Api.csproj";

    public static ImmutableArray<TemplateDescriptor> BuiltIn { get; } =
    [
        new(
            "aspnet-api",
            "1.0.1",
            "api",
            "Minimal ASP.NET Core API with greeting validation and xUnit v3/MTP tests.",
            ["name"],
            "services/<name>",
            [
                new("Solution.slnx", "{{ServiceStem}}.slnx"),
                new("README.md", "README.md"),
                new(".editorconfig", ".editorconfig"),
                new(".gitattributes", ".gitattributes"),
                new("global.json", "global.json"),
                new("Directory.Build.props", "Directory.Build.props"),
                new("Directory.Packages.props", "Directory.Packages.props"),
                new("NuGet.Config", "NuGet.Config"),
                new("Api.csproj", ApiProjectOutputPath),
                new("Program.cs", "src/{{ServiceStem}}.Api/Program.cs"),
                new("Greeting.cs", "src/{{ServiceStem}}.Api/Greeting.cs"),
                new("Api.Tests.csproj", "tests/{{ServiceStem}}.Api.Tests/{{ServiceStem}}.Api.Tests.csproj"),
                new("GreetingTests.cs", "tests/{{ServiceStem}}.Api.Tests/GreetingTests.cs")
            ])
    ];

    public static TemplateDescriptor? Find(string id)
    {
        return BuiltIn.FirstOrDefault(template => string.Equals(template.Id, id, StringComparison.Ordinal));
    }
}
