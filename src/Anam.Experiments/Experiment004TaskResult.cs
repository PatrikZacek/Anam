using Anam.Engine;
namespace Anam.Experiments;
/// <summary>Task-level evidence, including retained-state provenance and before/after snapshots.</summary>
public sealed record Experiment004TaskResult(string Phase, string Condition, string Family, int TaskIndex, int Target,
    bool RetainedState, bool Converged, int EpisodesRequired, int HoldoutPassed, int HoldoutTotal, bool ChangedDuringHoldout,
    long Instructions, long Faults, int ActivatedNeurons, int ProgrammedNeurons, int SynapsesCreated, int SynapsesRemoved,
    int SelfModifications, int ValidCandidates, int InvalidCandidates, bool SuccessfulReuse,
    double CpuMilliseconds, long WorkingSetBytes, MachineSnapshot InitialSnapshot, MachineSnapshot FinalSnapshot, byte[] HoldoutInputs, byte[] HoldoutOutputs,
    IReadOnlyList<Experiment004Episode> Episodes, IReadOnlyList<MachineAuditEntry> Trace);
