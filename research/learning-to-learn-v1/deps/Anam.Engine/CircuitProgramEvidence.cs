namespace Anam.Engine;
/// <summary>Detached host-only provenance for one staged replacement; never written to learner feedback.</summary>
public sealed record CircuitProgramEvidence(int Target, string CodeHex, string Sha256);
