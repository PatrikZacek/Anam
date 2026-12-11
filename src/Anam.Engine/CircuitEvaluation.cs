namespace Anam.Engine;
/// <summary>Complete bounded fork execution evidence. Training score is separate from execution validity.</summary>
public sealed record CircuitEvaluation(bool Valid, byte Output, bool Ready, bool Correct, long Instructions,
    long Events, string StateSha256, ProtocolSnapshotV2 Final, MachineAuditEntry[] Trace)
{
    /// <summary>Opt-in actual multi-output records, absent from legacy evidence.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public OutputObservation[]? Outputs { get; init; }
    /// <summary>Opt-in bounded communication state for exact replay checks.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CommunicationSnapshot? Communication { get; init; }
}
