namespace Anam.Core;

/// <summary>Structured report with separate training and held-out outcomes.</summary>
public sealed record ExperimentReport(
    string Experiment,
    string Provider,
    int NeuronCount,
    bool TrainingPassed,
    bool HeldOutPassed,
    int HeldOutPassedCount,
    int HeldOutTotal,
    IReadOnlyList<ExperimentAttempt> Attempts,
    CorePlan? FinalPlan);
