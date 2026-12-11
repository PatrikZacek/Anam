using Anam.Engine;
namespace Anam.Experiments;
/// <summary>Deterministic evidence for a task and condition, including reconstructible endpoints.</summary>
public sealed record Experiment005Case(string Phase, string Condition, Experiment005Problem Problem,
    bool Converged, int EvaluationCorrect, int EvaluationTotal, byte[] EvaluationOutputs,
    bool ChangedDuringEvaluation, int ConventionalCandidates, bool ReusedStructure,
    MachineSnapshot Initial, MachineSnapshot Final, IReadOnlyList<Experiment005Episode> Episodes,
    IReadOnlyList<MachineAuditEntry> EvaluationTrace);