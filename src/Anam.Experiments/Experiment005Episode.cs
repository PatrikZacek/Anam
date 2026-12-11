using Anam.Engine;
namespace Anam.Experiments;
/// <summary>One batch, correctness-only feedback, and its complete VM causal trace.</summary>
public sealed record Experiment005Episode(int Number, int Correct, int Total, bool? Reward,
    long Instructions, int ActiveNeurons, int ProgrammedNeurons, IReadOnlyList<MachineAuditEntry> Trace);