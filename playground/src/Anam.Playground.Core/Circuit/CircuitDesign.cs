namespace Anam.Playground.Circuits;

/// <summary>
/// One neuron of a design. <see cref="Id"/> is stable for the life of the design; <see cref="Name"/> is free text.
/// <see cref="Watch"/> is the RAM cell shown on the node; <see cref="Display"/> is <c>lamp</c>, <c>number</c> or <c>none</c>.
/// <see cref="Cells"/> optionally names RAM cells for the replay (otherwise plain addresses are shown).
/// </summary>
public sealed record CircuitNode(
    string Id,
    string Name,
    string Source,
    double X = 0,
    double Y = 0,
    int? Watch = null,
    string Display = "none",
    Dictionary<int, string>? Cells = null);

/// <summary>A directed synapse between two nodes, by node id.</summary>
public sealed record CircuitEdge(string From, string To);

/// <summary>Example parameters a design may carry: the question, suggested inputs and notes for the visitor.</summary>
public sealed record CircuitExampleInfo(
    string Key,
    string Question,
    int[] SuggestedInputs,
    string? Note = null,
    string? InputHelp = null);

/// <summary>
/// The design only: nodes, wires, which node receives external input. Never contains execution state.
/// </summary>
public sealed record CircuitDesign(
    int Version,
    string Title,
    IReadOnlyList<CircuitNode> Nodes,
    IReadOnlyList<CircuitEdge> Edges,
    string? Input = null,
    CircuitExampleInfo? Example = null)
{
    public const int CurrentVersion = 1;
}

/// <summary>A problem found while validating or compiling a design. Node and line are set when known.</summary>
public sealed record BuildError(string? NodeId, int? Line, string Message);
