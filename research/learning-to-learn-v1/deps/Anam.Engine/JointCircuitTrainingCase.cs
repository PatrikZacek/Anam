namespace Anam.Engine;
/// <summary>Evaluator-private expected values ordered by the configured endpoint mapping.</summary>
public sealed record JointCircuitTrainingCase(CircuitTrainingInput[] Inputs, byte[] ExpectedOutputs);
