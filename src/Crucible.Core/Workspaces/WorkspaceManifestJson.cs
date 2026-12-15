using System.Text;
using System.Text.Json;

namespace Crucible.Core.Workspaces;

internal static class WorkspaceManifestJson
{
    private const int MaximumDepth = 32;
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static JsonDocument Parse(ReadOnlyMemory<byte> input)
    {
        if (input.Span.StartsWith(Encoding.UTF8.Preamble))
        {
            input = input[Encoding.UTF8.Preamble.Length..];
        }

        CheckSyntax(input.Span);
        return JsonDocument.Parse(input, new JsonDocumentOptions { MaxDepth = MaximumDepth });
    }

    private static void CheckSyntax(ReadOnlySpan<byte> input)
    {
        try
        {
            _ = StrictUtf8.GetCharCount(input);
        }
        catch (DecoderFallbackException ex)
        {
            throw SyntaxAt(input, ex.Index, "invalid UTF-8", "save the manifest as UTF-8.");
        }

        // The document parser's duplicate-property error has no source coordinates.
        var reader = new Utf8JsonReader(input, new JsonReaderOptions { MaxDepth = MaximumDepth });
        var objects = new Stack<HashSet<string>>();
        try
        {
            while (reader.Read())
            {
                switch (reader.TokenType)
                {
                    case JsonTokenType.StartObject:
                        objects.Push(new HashSet<string>(StringComparer.Ordinal));
                        break;
                    case JsonTokenType.EndObject:
                        _ = objects.Pop();
                        break;
                    case JsonTokenType.PropertyName:
                        if (!objects.Peek().Add(DecodeString(ref reader, input)))
                        {
                            throw SyntaxAt(input, reader.TokenStartIndex, "duplicate property", "keep only one occurrence of the property.");
                        }

                        break;
                    case JsonTokenType.String:
                        _ = DecodeString(ref reader, input);
                        break;
                }
            }
        }
        catch (JsonException ex)
        {
            var line = ex.LineNumber ?? 0;
            var lineInput = input;
            for (var index = 0L; index < line; index++)
            {
                lineInput = lineInput[(lineInput.IndexOf((byte)'\n') + 1)..];
            }

            var byteColumn = (int)Math.Clamp(ex.BytePositionInLine ?? 0, 0, lineInput.Length);
            throw Syntax(line + 1, TextColumn(lineInput[..byteColumn]), $"invalid JSON or nesting exceeds {MaximumDepth} levels", "check JSON syntax and nesting.");
        }
    }

    private static string DecodeString(ref Utf8JsonReader reader, ReadOnlySpan<byte> input)
    {
        try
        {
            return reader.GetString()!;
        }
        catch (InvalidOperationException)
        {
            throw SyntaxAt(input, reader.TokenStartIndex, "invalid Unicode escape", "use complete Unicode characters in JSON strings.");
        }
    }

    private static WorkspaceException SyntaxAt(ReadOnlySpan<byte> input, long offset, string reason, string action)
    {
        var prefix = input[..(int)Math.Clamp(offset, 0, input.Length)];
        var linePrefix = prefix[(prefix.LastIndexOf((byte)'\n') + 1)..];
        return Syntax(prefix.Count((byte)'\n') + 1, TextColumn(linePrefix), reason, action);
    }

    private static int TextColumn(ReadOnlySpan<byte> prefix)
    {
        var column = 1;
        foreach (var value in prefix)
        {
            // UTF-8 continuation bytes are part of the preceding character.
            if ((value & 0xC0) != 0x80)
            {
                column++;
            }
        }

        return column;
    }

    private static WorkspaceException Syntax(long line, long column, string reason, string action)
    {
        return new WorkspaceException("CRU-SYNTAX", FormattableString.Invariant($"{WorkspaceDirectory.ManifestName} $ (line {line}, column {column})"), reason, action);
    }
}
