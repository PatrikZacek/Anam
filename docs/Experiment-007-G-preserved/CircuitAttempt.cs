namespace Anam.Engine;
/// <summary>Detached transaction provenance. Rejection never publishes fork state.</summary>
public sealed record CircuitAttempt(int Number, int Author, int InstructionOffset, string DescriptorHex,
    string CandidateHex, string CandidateSha256, string BaseSha256, CircuitStateSnapshot? Base,
    string Status, bool ExecutionValid, byte TrainingScore, byte ExposedScore, bool Committed,
    long Instructions, long Events, string LiveBeforeTrialSha256, string LiveAfterTrialSha256,
    CircuitEvaluation[] Evaluations)
{
    /// <summary>Opt-in multi-program host provenance; omitted from legacy evidence.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CircuitProgramEvidence[]? Programs { get; init; }
    /// <summary>Evaluation failure/success reason, retained even when the neuron later aborts the transaction.</summary>
    public string EvaluationStatus { get; init; } = "";
}
