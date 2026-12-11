namespace Anam.Experiments;
/// <summary>Feedback-hidden generator coverage/period measurement, not a task-success claim.</summary>
public sealed record Experiment006DGenerationReport(string Strategy, int Seed, int Episodes, int RawGenerated,
    int Evaluated, int UniqueEvaluated, int ExecutableStructures, int DuplicateRejectedLocally,
    bool MatchesIndependentTraversal, bool NoLiveFaults, bool Resumable, string ScaffoldSha256);
