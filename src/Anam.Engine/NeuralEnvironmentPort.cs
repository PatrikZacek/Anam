namespace Anam.Engine;

/// <summary>Input-only experimental environment, independently of the permanently frozen Core.</summary>
public sealed class NeuralEnvironmentPort
{
    private readonly NeuralMachine _machine;

    internal NeuralEnvironmentPort(NeuralMachine machine) => _machine = machine;

    /// <summary>Replaces copied public training-only samples. Invalidates all earlier trial results; cannot install code.</summary>
    public void SetCircuitTraining(IReadOnlyList<CircuitTrainingCase> samples) => _machine.SetCircuitTraining(samples);

    /// <summary>Sets copied evaluator-only joint training labels; no labels are written into VM RAM.</summary>
    public void SetJointCircuitTraining(IReadOnlyList<JointCircuitTrainingCase> samples) => _machine.SetJointCircuitTraining(samples);

    /// <summary>Enqueues v3 input. Success means queued, not delivered; receiver rejection is explicit in diagnostics/audit.</summary>
    public bool ScheduleV3(int target, byte value, ushort correlation, long deliveryTick, long deadline)
        => _machine.ScheduleInputV3(target, value, correlation, deliveryTick, deadline);

    /// <summary>Schedules v2 input; false means malformed, expired, overlong or full queue.
    /// Correlations 1..65535 increase without wrap; newer epochs supersede incomplete pairs.</summary>
    public bool ScheduleV2(int target, byte value, ushort correlation, long deliveryTick, long deadline, SpikeKind kind = SpikeKind.Data)
        => _machine.ScheduleInputV2(target, value, correlation, deliveryTick, deadline, kind);

    /// <summary>Delivers one data stimulus; cannot modify programs or synapses.</summary>
    public void Stimulate(int target, byte value) => _machine.Inject(target, value);

    /// <summary>Delivers one bit of success/failure, not the correct answer.</summary>
    public void DeliverFeedback(int target, bool successful) => _machine.InjectFeedback(target, successful);
}
