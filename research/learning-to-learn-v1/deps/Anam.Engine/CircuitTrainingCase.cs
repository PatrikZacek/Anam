namespace Anam.Engine;
/// <summary>Training-only oracle sample. Inputs/labels are copied; labels are never returned to neuron instructions.</summary>
public sealed record CircuitTrainingCase(CircuitTrainingInput[] Inputs, byte ExpectedOutput);
