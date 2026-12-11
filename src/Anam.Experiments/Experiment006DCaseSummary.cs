namespace Anam.Experiments;
/// <summary>Compact task result; hashes link the summary to complete streamed evidence.</summary>
public sealed record Experiment006DCaseSummary(string Phase, string Condition, string Strategy, int Seed, byte TaskMask,
    bool Passed, string InitialScaffoldSha256, string InstalledProgramSha256, Experiment006DSearchMetrics Metrics);
