namespace Anam.Core;

/// <summary>One Core generation and test outcome, retained for reproducibility.</summary>
public sealed record ExperimentAttempt(int Number, string Provider, bool PassedTraining, string Feedback, CorePlan? Proposal);
