namespace Anam.Core;

/// <summary>A proposal that has passed instruction and graph validation.</summary>
public sealed record CompiledCorePlan(
    CorePlan SourcePlan,
    int InputNeuron,
    int IntermediateNeuron,
    int OutputNeuron,
    IReadOnlyDictionary<int, byte[]> Bytecodes);
