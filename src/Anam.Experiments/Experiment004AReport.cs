namespace Anam.Experiments;

/// <summary>Hardware evidence and explicit claim boundaries for milestone 004A.</summary>
public sealed record Experiment004AReport(string Experiment, string Origin, bool Passed,
    string Interpretation, double CpuMilliseconds, long PeakWorkingSetBytes, IReadOnlyList<Experiment004ACase> Cases);
