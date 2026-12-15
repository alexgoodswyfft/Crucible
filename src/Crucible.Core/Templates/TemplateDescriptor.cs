using System.Collections.Immutable;

namespace Crucible.Core.Templates;

public sealed record TemplateDescriptor(
    string Id,
    string Version,
    string Kind,
    string Description,
    ImmutableArray<string> RequiredInputs,
    string DefaultPath,
    ImmutableArray<TemplateAsset> Assets);
