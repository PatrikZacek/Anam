namespace Anam.Experiments;
/// <summary>Read-only external search evidence, never returned to a learning VM.</summary>
public sealed record Experiment006BaselineCandidate(int Index, string CodeHex, bool Valid, int Score, long Instructions);
