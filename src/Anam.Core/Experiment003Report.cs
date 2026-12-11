namespace Anam.Core;

/// <summary>Paired adaptation and ablation results; success is intentionally narrower than meta-learning.</summary>
public sealed record Experiment003Report(
    string Experiment,
    string SeedProvider,
    string MicrocodeOrigin,
    int NeuronCount,
    string InitialTask,
    string ChangedTask,
    bool Passed,
    Experiment003Outcome Adaptive,
    Experiment003Outcome NoPlasticity,
    Experiment003Outcome NoFeedback,
    CorePlan InitialCorePlan,
    string LearningAssembly);
