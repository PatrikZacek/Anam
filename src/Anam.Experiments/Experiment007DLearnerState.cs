namespace Anam.Experiments;
/// <summary>Copied VM-owned progress; genomes are syntax IDs, not expected labels.</summary>
public sealed record Experiment007DLearnerState(bool Initialized, bool Done, int Attempts, byte BestScore, byte BestFirst, byte BestSecond);
