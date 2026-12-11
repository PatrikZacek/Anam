namespace Anam.Engine;

/// <summary>Deterministic, event-driven host of many independent virtual neural microcontrollers.</summary>
public sealed partial class NeuralMachine
{
    private Neuron[] _neurons;
    private SynapticFabric _fabric;
    private readonly VirtualMachine _vm = new();
    private readonly BytecodeVerifier _verifier = new();
    private readonly PriorityQueue<SpikeEvent, (long Tick, long Sequence)> _queue = new();
    private readonly List<MachineAuditEntry> _audit = [];
    private readonly HashSet<int> _activated = [];
    /// <summary>Returns a detached audit snapshot.</summary>
    public IReadOnlyList<MachineAuditEntry> ReadAudit() => _audit.ToArray();
    /// <summary>Number of distinct neurons that received an event.</summary>
    public int ActivatedNeurons => _activated.Count;
    private long _nextSequence;
    private long _delivered;
    private long _transmitted;
    private long _executed;
    private long _faults;
    private long _forgotten;
    private long _programWrites;

    /// <summary>Configuration used by the machine.</summary>
    public SimulationOptions Options { get; }

    /// <summary>Current logical simulation tick.</summary>
    public long CurrentTick { get; private set; }

    /// <summary>Restricted entry point used by an external Core to control physical-style interfaces.</summary>
    public CorePort Core { get; }

    /// <summary>Environment input channel, distinct from Core's programming interface.</summary>
    public NeuralEnvironmentPort Environment { get; }

    /// <summary>Creates all virtual neurons in an initially blank state.</summary>
    public NeuralMachine(SimulationOptions? options = null)
    {
        Options = options ?? new SimulationOptions();
        Options.Validate();
        _neurons = Enumerable.Range(0, Options.NeuronCount)
            .Select(id => new Neuron(id, Options.MemoryBytes)).ToArray();
        _fabric = new SynapticFabric(Options.NeuronCount);
        _stateVersions = new long[Options.NeuronCount];
        Core = new CorePort(this);
        Environment = new NeuralEnvironmentPort(this);
    }

    /// <summary>Advances logical time and processes all scheduled spikes in deterministic order.</summary>
    public void RunUntil(long targetTick, CancellationToken cancellationToken = default)
    {
        try { RunUntilCore(targetTick, cancellationToken); }
        catch (Exception ex) when (ex is InvalidOperationException or OperationCanceledException)
        {
            _executionInterruptions++;
            foreach (var author in _stagedPrograms.Keys.Concat(_proposals.Keys).Distinct().ToArray())
                DiscardMultiProgramWork(author, "Scheduler interrupted; no publication");
            throw;
        }
    }

    private void RunUntilCore(long targetTick, CancellationToken cancellationToken)
    {
        if (targetTick < CurrentTick)
        {
            throw new ArgumentOutOfRangeException(nameof(targetTick), "Cannot run backwards in time.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var processedThisRun = 0;
        while (_queue.TryPeek(out var pending, out _) && pending.Tick <= targetTick)
        {
            cancellationToken.ThrowIfCancellationRequested();
            EnsureAuditCapacity(Options.LocalPlasticityV1 ? 2 * Options.InstructionBudget + Options.MaximumPendingEvents + 8 : _circuitScope == null ? Options.InstructionBudget + 2 : 4);
            if (_circuitScope != null && (_forkInstructionsRemaining <= 0 || _forkEventsRemaining <= 0))
                throw new InvalidOperationException("Circuit trial instruction/event budget exhausted.");
            if (++processedThisRun > Options.MaximumEventsPerRun)
            {
                throw new InvalidOperationException("Event budget exceeded; possible runaway feedback loop.");
            }

            if (Options.LocalPlasticityV1 && (_delivered >= 8192 || _executed >= 2_000_000)) throw new InvalidOperationException("Whole-exposure budget exhausted.");
            var spike = _queue.Dequeue();
            if (_circuitScope != null) { _forkEventsRemaining--; _forkEventsProcessed++; }
            CurrentTick = spike.Tick;
            if (spike.Envelope is { Version: 3 }) { ProcessV3(spike, cancellationToken); continue; }
            if (spike.Envelope is { } wire && !AcceptEnvelope(wire)) continue;
            ExecuteSpike(spike, cancellationToken);
        }

        CurrentTick = targetTick;
        foreach (var receiver in _receiversV3.Values) receiver.Expire(targetTick);
        if (Options.AuditEnabled && !Options.FrozenProgramsAndSynapses && Options.StructuralPlasticityEnabled && Options.DecayPerTick > 0)
        {
            var pruned = Enumerable.Range(0, _neurons.Length).SelectMany(i => _fabric.Outgoing(i))
                .Where(s => s.EffectiveStrength(CurrentTick, Options.DecayPerTick) < Options.PruneThreshold).ToArray();
            EnsureAuditCapacity(pruned.Length + _neurons.Count(n => n.Program.Length > 0));
            foreach (var synapse in pruned) Record("Substrate", synapse.Source, -1, "link-remove", synapse.Target, true,
                synapse.StoredStrength.ToString(System.Globalization.CultureInfo.InvariantCulture), "0", "Automatic decay/pruning");
        }
        if (Options.FrozenProgramsAndSynapses || !Options.StructuralPlasticityEnabled) return;
        _fabric.Prune(CurrentTick, Options.DecayPerTick, Options.PruneThreshold);
        foreach (var neuron in _neurons)
        {
            if (neuron.Program.Length > 0 && !neuron.Pinned &&
                !_fabric.HasConnections(neuron.Id) &&
                CurrentTick - neuron.LastActivityTick >= Options.ForgetAfterTicks)
            {
                Record("Substrate", neuron.Id, -1, "forget", neuron.Id, true, Convert.ToHexString(neuron.Program), "", "Idle unpinned neuron");
                neuron.Forget();
                _forgotten++;
            }
        }
    }

    private void ExecuteSpike(SpikeEvent spike, CancellationToken cancellationToken)
    {
            _delivered++;
            _stateVersions[spike.Target]++;
            var neuron = _neurons[spike.Target];
            neuron.MarkActive(CurrentTick);
            _activated.Add(neuron.Id);
            _activeCancellation = cancellationToken;
            if (Options.LocalPlasticityV1) Record("VM", neuron.Id, -1, "local-before", neuron.Id, true, Convert.ToHexString(neuron.Memory), "", $"source={spike.Envelope?.Source};correlation={spike.Envelope?.Correlation};input={spike.Value}");
            var result = _vm.Execute(neuron, spike.Value, Math.Min(Math.Min(Options.InstructionBudget, _forkInstructionsRemaining), Options.LocalPlasticityV1 ? (int)(2_000_000 - _executed) : int.MaxValue),
                value => { if (spike.Envelope is { } envelope) TransmitV2(spike.Target, value, envelope); else Transmit(spike.Target, value); }, spike.Kind, Options.SelfModificationEnabled && !Options.FrozenProgramsAndSynapses,
                Options.GeneralizedEditingEnabled && !Options.FrozenProgramsAndSynapses ? new LocalHardware
                {
                    LocalOnly = Options.LocalPlasticityV1,
                    ValidateCommit = candidate => ValidateLocalCommit(neuron.Id, candidate),
                    TraceInstruction = Options.LocalPlasticityV1 ? (pc, opcode, registers) => Record("VM", neuron.Id, pc, "instruction", neuron.Id, true, opcode.ToString(), "", registers) : null,
                    TraceIndirectWrites = _circuitScope == null && _circuitLimits?.TraceIndirectWrites == true,
                    InCircuitTrial = _circuitScope != null,
                    CircuitBegin = (pc, address, length) => BeginCircuit(neuron.Id, pc, address, length),
                    CircuitTrial = (pc, remaining) => TrialCircuit(neuron.Id, pc, remaining),
                    CircuitCommit = pc => CommitCircuit(neuron.Id, pc),
                    CircuitAbort = pc => AbortCircuit(neuron.Id, pc),
                    AllowCommit = Options.SelfModificationEnabled,
                    MaximumProgramBytes = Options.MaximumProgramBytes,
                    ReserveAudit = () => EnsureAuditCapacity(2),
                    Audit = (pc, op, target, ok, before, after, detail) => Record("Neuron", neuron.Id, pc, op, target, ok, before, after, detail),
                    Recruit = code => Options.StructuralPlasticityEnabled ? Recruit(neuron.Id, code) : (byte)255,
                    Link = (pc, target, strength) => LocalLink(neuron.Id, pc, target, strength)
                } : null, spike.Envelope);
            Record("VM", neuron.Id, -1, "activation", neuron.Id, !result.Faulted, "", "",
                $"kind={spike.Kind};input={spike.Value};instructions={result.Instructions};fault={result.FaultMessage}");
            if (Options.LocalPlasticityV1) Record("VM", neuron.Id, -1, "local-after", neuron.Id, true, "", Convert.ToHexString(neuron.Memory), "");
            ObserveOutput(neuron.Id, spike.Envelope, !result.Faulted);
            _executed += result.Instructions;
            if (_circuitScope != null) _forkInstructionsRemaining -= result.Instructions;
            _programWrites += result.ProgramWrites;
            if (result.Faulted)
            {
                _faults++;
                DiscardMultiProgramWork(neuron.Id, "Author VM fault; no publication");
            }
    }

    /// <summary>Copies virtual RAM from the given neuron for inspection.</summary>
    public byte[] ReadMemory(int neuronId)
    {
        ValidateId(neuronId);
        return (byte[])_neurons[neuronId].Memory.Clone();
    }

    /// <summary>Copies the active bytecode of the given neuron.</summary>
    public byte[] ReadProgram(int neuronId)
    {
        ValidateId(neuronId);
        return (byte[])_neurons[neuronId].Program.Clone();
    }

    /// <summary>Copies all non-default neuron state, graph, event queue, counters and hardware limits.</summary>
    public MachineSnapshot CaptureSnapshot() => new(1, Options, Core.IsFrozen, _nextSequence, GetStatistics(), _activated.Order().ToArray(),
        _neurons.Where(n => n.Program.Length > 0 || _activated.Contains(n.Id)).Select(n => new NeuronStateSnapshot(n.Id,
            Convert.ToHexString(n.Program), Convert.ToHexString(n.Memory), n.Candidate == null ? null : Convert.ToHexString(n.Candidate),
            n.SavedProgram == null ? null : Convert.ToHexString(n.SavedProgram), n.Pinned, n.LastActivityTick)).ToArray(),
        Enumerable.Range(0, _neurons.Length).SelectMany(i => _fabric.Outgoing(i)).Select(s => new SynapseStateSnapshot(s.Source, s.Target, s.StoredStrength, s.LastUpdatedTick)).ToArray(),
        _queue.UnorderedItems.Select(e => e.Element).OrderBy(e => e.Tick).ThenBy(e => e.Sequence).Select(e => new EventStateSnapshot(e.Tick, e.Sequence, e.Target, e.Value, e.Kind)).ToArray());

    /// <summary>Returns reproducible machine counters and the current graph size.</summary>
    public MachineStatistics GetStatistics() => new(
        CurrentTick,
        Options.NeuronCount,
        _neurons.Count(n => n.Program.Length > 0),
        _fabric.Count,
        _queue.Count,
        _delivered,
        _transmitted,
        _executed,
        _faults,
        _forgotten,
        _programWrites);

    internal void Install(int neuronId, ReadOnlySpan<byte> program, bool pinned, string provenance)
    {
        ValidateId(neuronId);
        if (program.Length > Options.MaximumProgramBytes)
        {
            throw new ArgumentException("Program exceeds the neuron's bytecode capacity.", nameof(program));
        }

        _verifier.Verify(program);
        EnsureAuditCapacity(1);
        Record("Core", -1, -1, "install", neuronId, true, Convert.ToHexString(_neurons[neuronId].Program), Convert.ToHexString(program), provenance);
        _stateVersions[neuronId]++;
        _neurons[neuronId].Install(program, pinned, CurrentTick);
    }

    internal void Connect(int source, int target, float initialStrength)
    {
        ValidateId(source);
        ValidateId(target);
        if (source == target)
        {
            throw new ArgumentException("Self-links are disabled in experiment 001.");
        }

        if (float.IsNaN(initialStrength) || initialStrength <= Options.PruneThreshold || initialStrength > 1f)
        {
            throw new ArgumentOutOfRangeException(nameof(initialStrength));
        }

        if (_fabric.Count >= Options.MaximumSynapses) throw new InvalidOperationException("Synapse budget exceeded.");
        EnsureAuditCapacity(1);
        _stateVersions[source]++; _stateVersions[target]++;
        _fabric.Connect(source, target, initialStrength, CurrentTick);
        Record("Core", -1, -1, "link-create", target, true, "", initialStrength.ToString(System.Globalization.CultureInfo.InvariantCulture), $"source={source}");
    }

    internal void Inject(int neuronId, byte value)
    {
        ValidateId(neuronId);
        if (Options.SpikeProtocolV2) throw new InvalidOperationException("V2 input requires a correlation and deadline.");
        Queue(new SpikeEvent(CurrentTick + 1, _nextSequence++, neuronId, value));
    }

    internal void InjectFeedback(int neuronId, bool successful)
    {
        ValidateId(neuronId);
        if (Options.SpikeProtocolV2) throw new InvalidOperationException("V2 input requires a correlation and deadline.");
        Queue(new SpikeEvent(CurrentTick + 1, _nextSequence++, neuronId,
            successful ? (byte)1 : (byte)0, SpikeKind.Feedback));
    }

    private void Transmit(int source, byte value)
    {
        EnsureAuditCapacity(_fabric.Outgoing(source).Count + 1);
        foreach (var connection in _fabric.Outgoing(source))
        {
            var strength = connection.EffectiveStrength(CurrentTick, Options.FrozenProgramsAndSynapses || !Options.StructuralPlasticityEnabled ? 0 : Options.DecayPerTick);
            if (strength < Options.PruneThreshold)
            {
                continue;
            }

            var output = (byte)Math.Clamp((int)Math.Round(value * strength), 0, 255);
            if (output == 0)
            {
                continue;
            }

            if (!Options.FrozenProgramsAndSynapses && Options.StructuralPlasticityEnabled)
            {
                var previous = connection.StoredStrength;
                if (Options.AuditEnabled && (Options.DecayPerTick != 0 || Options.ReinforcementPerSpike != 0)) EnsureAuditCapacity(1);
                connection.Reinforce(CurrentTick, Options.DecayPerTick, Options.ReinforcementPerSpike);
                if (previous != connection.StoredStrength) Record("Substrate", source, -1, "link-set", connection.Target, true,
                    previous.ToString(System.Globalization.CultureInfo.InvariantCulture), connection.StoredStrength.ToString(System.Globalization.CultureInfo.InvariantCulture), "Transmission plasticity");
            }
            Queue(new SpikeEvent(CurrentTick + 1, _nextSequence++, connection.Target, output));
            _transmitted++;
        }
    }

    private void Queue(SpikeEvent spike)
    {
        if (_queue.Count >= Options.MaximumPendingEvents) throw new InvalidOperationException("Pending event budget exceeded.");
        if (_circuitScope != null && !_circuitScope.Contains(spike.Target))
            throw new InvalidOperationException("Circuit trial event crosses its declared boundary.");
        _stateVersions[spike.Target]++;
        _queue.Enqueue(spike, (spike.Tick, spike.Sequence));
        _peakQueueOccupancy = Math.Max(_peakQueueOccupancy, _queue.Count);
    }

    private byte Recruit(int source, byte[] code)
    {
        for (var target = Math.Max(0, source - Options.RecruitmentRadius);
             target <= Math.Min(254, Math.Min(_neurons.Length - 1, source + Options.RecruitmentRadius)); target++)
        {
            if ((_circuitScope != null && !_circuitScope.Contains(target)) || target == source || _neurons[target].Program.Length != 0 || _fabric.HasConnections(target)) continue;
            _stateVersions[target]++;
            _neurons[target].Install(code, false, CurrentTick);
            return (byte)target;
        }
        return 255;
    }

    private bool LocalLink(int source, int pc, byte target, byte strength)
    {
        var existing = target < _neurons.Length ? _fabric.Outgoing(source).FirstOrDefault(s => s.Target == target) : null;
        var valid = (!Options.LocalPlasticityV1 || (_localContracts.TryGetValue(source, out var local) && local.SynapsesEnabled && local.OutgoingTargets.Contains(target))) && (_circuitScope == null || _circuitScope.Contains(target)) && Options.StructuralPlasticityEnabled && target < _neurons.Length && target != source && Math.Abs(target - source) <= Options.RecruitmentRadius &&
            (strength == 0 && existing != null || (strength / 255f > Options.PruneThreshold && (existing != null || _fabric.Count < Options.MaximumSynapses)));
        if (valid) { _stateVersions[source]++; _stateVersions[target]++; _fabric.Set(source, target, strength / 255f, CurrentTick); }
        Record("Neuron", source, pc, strength == 0 ? "link-remove" : existing == null ? "link-create" : "link-set", target, valid,
            existing?.StoredStrength.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "", strength.ToString(), "Explicit local synapse instruction");
        return valid;
    }

    private void EnsureAuditCapacity(int count)
    {
        if (Options.AuditEnabled && _audit.Count + count > Options.MaximumAuditRecords)
            throw new InvalidOperationException("Audit capacity exhausted; stopped before losing evidence.");
    }

    private void Record(string origin, int actor, int pc, string operation, int target, bool success, string before, string after, string detail)
    {
        if (!Options.AuditEnabled) return;
        EnsureAuditCapacity(1);
        _audit.Add(new MachineAuditEntry(CurrentTick, origin, actor, pc, operation, target, success, before, after, detail));
    }

    private void ValidateId(int neuronId)
    {
        if ((uint)neuronId >= (uint)_neurons.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(neuronId));
        }
    }
}
