namespace Anam.Experiments;
/// <summary>Sequential scientific gates and compact results; large trace objects are never accumulated here.</summary>
public sealed record Experiment006DRunSummary(string PublicStatus, string SealedStatus, int SealedTasksGenerated,
    Experiment006DCaseSummary[] Cases, Experiment006DBaselineSummary[] Baselines, Experiment006DMeasurement[] Measurements);
