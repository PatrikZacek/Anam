namespace Anam.Experiments;
/// <summary>Only proof outcome and digest cross the analysis boundary; reference bytecode is intentionally absent.</summary>
public sealed record Experiment006DProof(string Family, byte Mask, bool Representable, string WitnessSha256, int VmHeldOutCorrect);
