using Anam.Engine;

namespace Anam.Core;

/// <summary>Measured adaptation trajectory for one independently initialized machine.</summary>
public sealed record Experiment003Outcome(
    string Condition,
    bool PlasticityEnabled,
    bool FeedbackEnabled,
    bool CoreFrozen,
    bool Converged,
    int Episodes,
    int HeldOutPassed,
    int HeldOutTotal,
    byte InitialCoefficient,
    byte FinalCoefficient,
    MachineStatistics Statistics,
    IReadOnlyList<Experiment003Episode> Trace);
