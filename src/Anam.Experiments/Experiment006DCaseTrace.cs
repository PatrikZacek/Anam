using Anam.Engine;
namespace Anam.Experiments;
/// <summary>Complete single-run evidence, serialized and released before the next run.</summary>
public sealed record Experiment006DCaseTrace(Experiment006DCaseSummary Summary, ProtocolSnapshotV2 Initial,
    ProtocolSnapshotV2 Final, CircuitAttempt[] Attempts, MachineAuditEntry[] Trace,
    Experiment006DEpisode[] Episodes, Experiment006DHeldOutRow[] HeldOut);
