namespace Anam.Engine;

/// <summary>Exact bounded trace; program snapshots are hex; actor -1 denotes the host/substrate.</summary>
public sealed record MachineAuditEntry(long Tick, string Origin, int Actor, int InstructionOffset,
    string Operation, int Target, bool Success, string Before, string After, string Detail);
