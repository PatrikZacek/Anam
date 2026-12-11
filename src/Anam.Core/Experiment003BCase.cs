namespace Anam.Core;

/// <summary>One sealed or development scenario, initialized with a fresh, frozen machine.</summary>
public sealed record Experiment003BCase(
    string Condition,
    byte TargetCoefficient,
    bool CoreFrozen,
    bool Converged,
    int Episodes,
    int HoldoutPassed,
    int HoldoutTotal,
    byte InitialCoefficient,
    byte FinalCoefficient,
    long ProgramWrites,
    long MachineFaults,
    bool ProgramChangedDuringHoldout,
    IReadOnlyList<Experiment003BEpisode> Trace);
