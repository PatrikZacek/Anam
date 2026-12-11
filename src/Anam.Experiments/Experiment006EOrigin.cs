namespace Anam.Experiments;
/// <summary>VM-written parent identities, selected cell, operation and post-episode memory; runner never selects parents.</summary>
public sealed record Experiment006EOrigin(int Candidate, int Parent, int Donor, string Method, int Cell, string AuthorRam, string ResultingProgramSha256, int[] ConstructionInstructionOffsets);
