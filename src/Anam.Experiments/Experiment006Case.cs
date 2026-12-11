using Anam.Engine;
namespace Anam.Experiments;
/// <summary>One complete public communication scenario; no learning or sealed evaluation.</summary>
public sealed record Experiment006Case(string Schedule, byte Left, byte Right, bool ExpectedReady,
    bool Passed, byte[] ReceiverRam, ProtocolSnapshotV2 Initial, ProtocolSnapshotV2 Final, MachineAuditEntry[] Trace);
