namespace Anam.Experiments;
/// <summary>Nondeterministic process measurements, excluded from deterministic trace identity.</summary>
public sealed record Experiment006DMeasurement(string Phase, string Condition, int Seed, double CpuMilliseconds, long WorkingSetBytes);
