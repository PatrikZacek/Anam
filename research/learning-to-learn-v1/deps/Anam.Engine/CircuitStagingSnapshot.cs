namespace Anam.Engine;
/// <summary>Bounded host diagnostics for one author's staged programs.</summary>
public sealed record CircuitStagingSnapshot(int Author, CircuitProgramEvidence[] Programs);
