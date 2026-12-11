namespace Anam.Core;

/// <summary>Information given to the Core program generator, excluding held-out evaluation examples.</summary>
public sealed record CoreRequest(
    string TaskDescription,
    int NeuronCount,
    int ProgramLimitBytes,
    int MemoryBytes,
    string? PreviousFeedback,
    int AttemptNumber);
