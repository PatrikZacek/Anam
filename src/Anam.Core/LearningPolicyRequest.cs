namespace Anam.Core;

/// <summary>Core-visible ISA constraints and development-only feedback for experiment 003B.</summary>
public sealed record LearningPolicyRequest(
    int AttemptNumber,
    int MaximumProgramBytes,
    int InstructionBudget,
    int MaximumEpisodes,
    string? PreviousDevelopmentFeedback);
