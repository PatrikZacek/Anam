namespace Anam.Experiments;
/// <summary>Finite grammar characterization, with a complete straight-line semantic census and static branch census.</summary>
public sealed record Experiment006DSpaceReport(int CanonicalCells, long ByteDistinctPrograms, long OldRawTokenCombinations,
    long ProgramsWithBranches, long ProgramsWithUnreachableCells, long ProgramsWithPotentialCycles,
    long StraightLinePrograms, int[] FullRegisterStatesByDepth, int[] OutputBehaviorsByDepth, long StateTransitions,
    int BooleanBehaviorsAtDepthThree, Experiment006DProof[] Proofs, string Limitations);
