namespace Anam.Engine;
/// <summary>Private immutable proposal content and base fork; never exposed through a public state object.</summary>
internal sealed class CircuitProposal
{
    public required int AuditIndex { get; init; }
    public required int[] Members { get; init; }
    public required int ProgramTarget { get; init; }
    public required byte[] Code { get; init; }
    public required CircuitLinkEdit[] Links { get; init; }
    public required string BaseHash { get; init; }
    public required long TrainingVersion { get; init; }
    public required NeuralMachine BaseMachine { get; init; }
    public CircuitProgramReplacement[]? Replacements { get; init; }
    public bool TrialConsumed { get; set; }
    public bool TrialValid { get; set; }
}
