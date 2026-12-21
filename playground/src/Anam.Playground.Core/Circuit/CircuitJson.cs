using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Anam.Playground.Circuits;

/// <summary>
/// The saved form of a design: versioned JSON with stable ids, names, positions, source, directed edges, the input
/// target, watch settings and example parameters. It never contains execution state.
/// Import parses into a temporary design and validates the whole of it; the caller replaces its work only on success.
/// </summary>
public static class CircuitJson
{
    /// <summary>Largest document accepted, in characters.</summary>
    public const int MaxDocumentChars = 200_000;

    /// <summary>
    /// Most UTF-8 bytes a document within <see cref="MaxDocumentChars"/> can take: one UTF-16 unit is at most three bytes
    /// (a surrogate pair is two units and four bytes). The page refuses larger files before decoding them.
    /// </summary>
    public const int MaxDocumentBytes = 3 * MaxDocumentChars;

    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        AllowTrailingCommas = false,
        MaxDepth = 16,
        WriteIndented = true,
        // Saved files are read as JSON, never embedded in HTML: write letters such as "ř" as themselves rather than
        // as six-character escapes, so a program's comments cost what they look like.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>The canonical text of a design, as exported.</summary>
    public static string Serialize(CircuitDesign design) => JsonSerializer.Serialize(design, Options);

    /// <summary>What saving a design produced: the document, or why it cannot be saved, plus any build problems.</summary>
    public sealed record SaveResult(string? Document, string? Refusal, List<BuildError> Errors);

    /// <summary>
    /// Saves a design. A design that builds is saved only if the document opens again as the same design, so a
    /// successful export of a working circuit can always be reopened. A design with build problems is still saved
    /// (the caller warns that it will open only once fixed), but never one larger than import accepts.
    /// </summary>
    public static SaveResult Save(CircuitDesign design)
    {
        var errors = new List<BuildError>();
        CircuitSession.Validate(design, errors);
        string document = Serialize(design);
        if (document.Length > MaxDocumentChars)
            return new(null, $"This design is too large to save: the file would be {document.Length.ToString("N0", CultureInfo.InvariantCulture)} characters long, and a circuit file can be at most {MaxDocumentChars.ToString("N0", CultureInfo.InvariantCulture)} characters. Shorten the longest programs or their comments.", errors);
        if (errors.Count == 0)
        {
            var back = new List<BuildError>();
            var reopened = Parse(document, back);
            if (reopened is null || Serialize(reopened) != document)
                return new(null, "This design could not be saved in a form that opens again" + (back.Count > 0 ? $": {back[0].Message}" : "."), errors);
        }
        return new(document, null, errors);
    }

    /// <summary>
    /// Parses and validates a document, including compiling every program. Returns the design only when it could be
    /// built as it is; otherwise null with the reasons.
    /// </summary>
    public static CircuitDesign? Parse(string? text, List<BuildError> errors)
    {
        if (string.IsNullOrWhiteSpace(text)) { errors.Add(new(null, null, "The file is empty.")); return null; }
        if (text.Length > MaxDocumentChars) { errors.Add(new(null, null, $"The file is longer than {MaxDocumentChars.ToString("N0", CultureInfo.InvariantCulture)} characters.")); return null; }
        CircuitDesign? design;
        try { design = JsonSerializer.Deserialize<CircuitDesign>(text, Options); }
        catch (JsonException e)
        {
            errors.Add(new(null, null, Describe(e)));
            return null;
        }
        if (design is null) { errors.Add(new(null, null, "This is not a circuit design file.")); return null; }
        CircuitSession.Validate(design, errors);
        return errors.Count == 0 ? design : null;
    }

    // Runtime JSON messages are trimmed to resource keys in the browser build, so describe the
    // problem from its position instead of passing the library text through.
    private static string Describe(JsonException e)
    {
        string where = e.LineNumber is long line ? $" near line {line + 1}" : "";
        string field = e.Path is { Length: > 1 } path && path != "$" ? $" (at {path.TrimStart('$', '.')})" : "";
        return $"This is not a circuit design file: it is not valid JSON in the expected shape{where}{field}.";
    }
}
