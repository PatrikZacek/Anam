namespace Anam.Engine;
/// <summary>Opaque detached checkpoint. Restoration clones state again, so repeated restores cannot alias.</summary>
public sealed class MachineCheckpoint
{
    private readonly NeuralMachine _machine;
    internal MachineCheckpoint(NeuralMachine machine) => _machine = machine;
    /// <summary>Restores a fresh machine with exact pending communication, RAM, programs, counters and audit.</summary>
    public NeuralMachine Restore() => _machine.CloneCheckpoint();
}
