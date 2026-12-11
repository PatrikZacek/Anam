namespace Anam.Core;

/// <summary>Validated neuron learning microcode and the sole mutable coefficient address.</summary>
public sealed record AdaptiveStageProgram(byte[] Bytecode, int CoefficientAddress, string Assembly);
