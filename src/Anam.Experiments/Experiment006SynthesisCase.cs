using Anam.Engine;
namespace Anam.Experiments;
/// <summary>One frozen learner's complete public or sealed search/evaluation record.</summary>
public sealed record Experiment006SynthesisCase(string Phase, string Condition, int Seed, byte TaskMask,
    int CandidateCount, int ExecutableStructures, int EvaluationCorrect, int EvaluationTotal,
    bool NewComposition, int CodeAblationCorrect, bool EvaluationChangedCodeOrTopology,
    string InitialLibrarySha256, string InstalledProgramSha256, ProtocolSnapshotV2 Initial,
    ProtocolSnapshotV2 Final, CircuitAttempt[] Attempts, MachineAuditEntry[] Trace);
