using Anam.Engine;
namespace Anam.Experiments;
/// <summary>Complete circuit hardware demonstration, with explicit supplied-template provenance.</summary>
public sealed record Experiment006BCase(string Name, bool Passed, bool ExecutionValid, bool Committed,
    bool TrialLeftLiveCircuitIdentical, ProtocolSnapshotV2 Initial, ProtocolSnapshotV2 Final,
    CircuitAttempt[] Attempts, MachineAuditEntry[] Trace);
