namespace Anam.Experiments;
/// <summary>Budget-matched conventional search result; candidate work excludes VM-constructor overhead.</summary>
public sealed record Experiment006BaselineResult(string Phase, int Seed, byte TaskMask, int BestTrainingScore,
    int EvaluationCorrect, int EvaluationTotal, Experiment006BaselineCandidate[] Candidates);
