namespace Anam.Core;

/// <summary>One measured trial and the locally changed parameter after its feedback event.</summary>
public sealed record Experiment003Episode(
    int Index,
    byte Input,
    byte Expected,
    byte Actual,
    bool Correct,
    byte CoefficientAfterFeedback,
    long TotalProgramWrites);
