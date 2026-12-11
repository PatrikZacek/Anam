namespace Anam.Experiments;
/// <summary>Research-only conventional-search evidence, kept separate from neuron provenance.</summary>
public sealed record Experiment006DBaselineTrace(Experiment006DBaselineSummary Summary,
    Experiment006DBaselineTrial[] Trials, Experiment006DHeldOutRow[] HeldOut);
