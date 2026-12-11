namespace Anam.Engine;

/// <summary>API exposed to the Core programmer; does not expose the machine's internal objects.</summary>
public sealed class CorePort
{
    private readonly NeuralMachine _machine;
    private bool _frozen;

    /// <summary>True when Core can no longer install programs, connect neurons, or send stimuli.</summary>
    public bool IsFrozen => _frozen;

    /// <summary>Permanently prevents any further Core-issued commands to this machine.</summary>
    public void Freeze() => _frozen = true;

    private void EnsureNotFrozen()
    {
        if (_frozen) throw new InvalidOperationException("Core is frozen; only the environment can deliver stimuli or feedback.");
    }

    internal CorePort(NeuralMachine machine) => _machine = machine;

    /// <summary>Configures local-only mutation permissions before irreversible freeze.</summary>
    public void ConfigureLocalPlasticity(LocalPlasticityContract contract) { EnsureNotFrozen(); _machine.ConfigureLocalPlasticity(contract); }

    /// <summary>Configures bounded circuit hardware before irreversible freeze; cannot choose candidate bytes.</summary>
    public void ConfigureCircuitTrials(CircuitTrialLimits limits)
    {
        EnsureNotFrozen();
        _machine.ConfigureCircuitTrials(limits);
    }

    /// <summary>Configures one bounded v3 receiver before freeze.</summary>
    public void ConfigureCorrelationReceiver(CorrelationReceiverContract contract)
    {
        EnsureNotFrozen(); _machine.ConfigureCorrelationReceiver(contract);
    }

    /// <summary>Configures the opt-in bounded output mapping before Core freeze.</summary>
    public void ConfigureOutputObservation(OutputObservationContract contract)
    {
        EnsureNotFrozen(); _machine.ConfigureOutputObservation(contract);
    }

    /// <summary>Installs bytecode onto a specific virtual neuron.</summary>
    /// <param name="neuronId">Target virtual neuron.</param>
    /// <param name="program">Machine code compatible with the Anam ISA.</param>
    /// <param name="pinned">Exempts essential bootstrapping programs from automatic forgetting.</param>
    /// <param name="provenance">Human-readable external author/source attribution.</param>
    public void InstallProgram(int neuronId, ReadOnlySpan<byte> program, bool pinned = false, string provenance = "External Core")
    {
        EnsureNotFrozen();
        _machine.Install(neuronId, program, pinned, provenance);
    }

    /// <summary>Creates a directed synapse in the simulated substrate.</summary>
    public void Connect(int source, int target, float initialStrength = 0.8f)
    {
        EnsureNotFrozen();
        _machine.Connect(source, target, initialStrength);
    }

    /// <summary>Injects a stimulus into a neuron on the next simulation tick.</summary>
    public void Stimulate(int target, byte value)
    {
        EnsureNotFrozen();
        _machine.Inject(target, value);
    }
}
