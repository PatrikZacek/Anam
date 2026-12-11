namespace Anam.Core;

/// <summary>Validated bytecode with a single self-modifiable computation coefficient.</summary>
public sealed record CompiledLearningPolicy(byte[] Bytecode, int CoefficientAddress, string Assembly);
