namespace Anam.Core;

/// <summary>
/// Experiment 003B result: Core-programmed bounded-search learning, not emergent
/// general intelligence, spontaneous learning-policy discovery, or consciousness.
/// </summary>
public sealed record Experiment003BReport(
    string Experiment,
    string SeedProvider,
    string PolicyProvider,
    string Interpretation,
    int NeuronCount,
    int Seed,
    bool Passed,
    bool DevelopmentPassed,
    int SealedPassed,
    int SealedTotal,
    IReadOnlyList<LearningPolicyAttempt> Attempts,
    IReadOnlyList<Experiment003BCase> Development,
    IReadOnlyList<Experiment003BCase> Sealed,
    IReadOnlyList<Experiment003BCase> NoPlasticity,
    IReadOnlyList<Experiment003BCase> NoFeedback,
    string? AcceptedLearningAssembly);
