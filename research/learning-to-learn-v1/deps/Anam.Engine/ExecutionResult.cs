namespace Anam.Engine;

/// <summary>Budget and fault outcome of running one neuron's program.</summary>
internal readonly record struct ExecutionResult(int Instructions, bool Faulted, string? FaultMessage, int ProgramWrites = 0);
