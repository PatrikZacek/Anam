using System.Text.Json.Serialization;

namespace Anam.Core;

/// <summary>Directed connection proposed by Core; strength is clamped by experiment validation.</summary>
public sealed record SynapseProposal(
    [property: JsonPropertyName("from")] int From,
    [property: JsonPropertyName("to")] int To,
    [property: JsonPropertyName("strength")] float Strength);
