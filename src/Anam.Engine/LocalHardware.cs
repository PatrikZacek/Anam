namespace Anam.Engine;

/// <summary>Only virtual hardware capabilities passed to the interpreter.</summary>
internal sealed class LocalHardware
{
    public bool LocalOnly { get; init; }
    public Func<byte[], bool>? ValidateCommit { get; init; }
    public Action<int, byte, string>? TraceInstruction { get; init; }
    public bool TraceIndirectWrites { get; init; }
    public bool InCircuitTrial { get; init; }
    public Func<int, byte, byte, byte>? CircuitBegin { get; init; }
    public Func<int, int, CircuitTrialOutcome>? CircuitTrial { get; init; }
    public Func<int, byte>? CircuitCommit { get; init; }
    public Action<int>? CircuitAbort { get; init; }
    public required Action ReserveAudit { get; init; }
    public required Action<int, string, int, bool, string, string, string> Audit { get; init; }
    public required Func<byte[], byte> Recruit { get; init; }
    public required Func<int, byte, byte, bool> Link { get; init; }
    public required bool AllowCommit { get; init; }
    public required int MaximumProgramBytes { get; init; }
}
