namespace Anam.Experiments;
/// <summary>Conventional systematic search with identical candidate grammar and trial ceilings.</summary>
public sealed record Experiment006DBaselineSummary(string Phase, int Seed, byte Mask, int Candidates, int UniqueCandidates,
    int ValidCandidates, int DistinctBehaviors, int BestTrainingScore, int Correct, int Total,
    long TrialInstructions, long TrialEvents, int Prefix64Candidates, int Prefix64Best);
