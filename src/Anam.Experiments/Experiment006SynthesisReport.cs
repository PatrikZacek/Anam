namespace Anam.Experiments;
/// <summary>Public gate, conditional sealed outcomes and separate read-only baselines.</summary>
public sealed record Experiment006SynthesisReport(string Status, bool PublicGatePassed, int SealedTasksGenerated,
    string Interpretation, Experiment006SynthesisCase[] Cases, Experiment006BaselineResult[] Baselines);
