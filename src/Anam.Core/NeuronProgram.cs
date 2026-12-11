using System.Text.Json.Serialization;

namespace Anam.Core;

/// <summary>Symbolic bytecode to install on one of the blank virtual neurons.</summary>
public sealed record NeuronProgram(
    [property: JsonPropertyName("id")] int Id,
    [property: JsonPropertyName("assembly")] string Assembly);
