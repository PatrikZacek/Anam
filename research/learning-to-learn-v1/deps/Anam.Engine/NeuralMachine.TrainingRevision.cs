namespace Anam.Engine;

public sealed partial class NeuralMachine
{
    /// <summary>Opaque revision counter only; exposes neither training inputs nor expected outputs.</summary>
    public long CircuitTrainingRevision => _trainingVersion;
}
