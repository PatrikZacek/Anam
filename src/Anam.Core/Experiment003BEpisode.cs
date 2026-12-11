namespace Anam.Core;

/// <summary>One environment interaction, including actual output and local program edits.</summary>
public sealed record Experiment003BEpisode(int Index, byte Input, byte Expected, byte Actual,
    bool Correct, byte CoefficientAfterFeedback, long CumulativeProgramWrites);
