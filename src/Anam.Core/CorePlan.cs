using System.Text.Json.Serialization;

namespace Anam.Core;

/// <summary>A complete hardware-style programming proposal issued by Core.</summary>
public sealed record CorePlan(
    [property: JsonPropertyName("inputNeuron")] int InputNeuron,
    [property: JsonPropertyName("outputNeuron")] int OutputNeuron,
    [property: JsonPropertyName("neurons")] IReadOnlyList<NeuronProgram> Neurons,
    [property: JsonPropertyName("connections")] IReadOnlyList<SynapseProposal> Connections);
