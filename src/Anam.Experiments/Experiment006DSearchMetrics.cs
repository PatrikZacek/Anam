namespace Anam.Experiments;
/// <summary>Execution validity, structural novelty, observable behavior and efficiency are separate measurements.</summary>
public sealed record Experiment006DSearchMetrics(int Episodes, int RawGenerated, int EvaluatedCandidates,
    int UniqueCandidates, int DuplicateCandidates, double DuplicateRate, int LocallyRejectedDuplicates,
    int UniqueExecutableStructures, int DistinctBehaviors, int InvalidCandidates, byte BestTrainingScore,
    int PerfectTrainingCandidates, int Installs, int RejectedCommits, int NeuronsRecruited, int Links,
    long VmInstructions, long TrialInstructions, long TrialEvents, long LiveFaults, int Correct, int Total,
    int AblatedCorrect, int Prefix64Evaluated, int Prefix64Unique, byte Prefix64Best, bool NovelInstalledStructure,
    bool EvaluationPreservedCodeAndTopology, bool PostFreezeCoreUntouched, bool UniquenessPassed);
