namespace Anam.Core;

/// <summary>One Core candidate, validated on development tasks only.</summary>
public sealed record LearningPolicyAttempt(int Number, bool DevelopmentPassed,
    string Feedback, string? Assembly);
