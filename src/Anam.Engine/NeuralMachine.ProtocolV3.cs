namespace Anam.Engine;
public sealed partial class NeuralMachine
{
    private readonly Dictionary<int, CorrelationReceiver> _receiversV3 = [];
    private int _peakQueueOccupancy;
    internal void ConfigureCorrelationReceiver(CorrelationReceiverContract contract)
    {
        contract.Validate(Options);
        if (Options.CorrelationProtocolVersion != 3 || _receiversV3.ContainsKey(contract.Target))
            throw new InvalidOperationException("V3 must be explicitly selected and configured once per receiver.");
        _receiversV3.Add(contract.Target, new(contract));
    }
    internal bool ScheduleInputV3(int target, byte value, ushort correlation, long tick, long deadline)
    {
        if (Options.CorrelationProtocolVersion != 3 || !_receiversV3.ContainsKey(target) || correlation == 0 ||
            tick <= CurrentTick || deadline < tick || deadline - CurrentTick > 1024 ||
            _queue.Count >= Options.MaximumPendingEvents || _nextSequence == long.MaxValue) return false;
        EnsureAuditCapacity(1);
        var envelope = new SpikeEnvelopeV2(3, 255, (byte)target, value, SpikeKind.Data, correlation, deadline);
        Record("Environment", 255, -1, "input-v3", target, true, "", "", $"sequence={_nextSequence};delivery={tick};correlation={correlation};payload={value};deadline={deadline}");
        Queue(new(tick, _nextSequence++, target, value, SpikeKind.Data, envelope));
        return true;
    }
    private void ProcessV3(SpikeEvent spike, CancellationToken token)
    {
        if (!_receiversV3.TryGetValue(spike.Target, out var receiver))
            throw new InvalidOperationException("V3 target lacks a receiver contract.");
        _stateVersions[spike.Target]++;
        var batch = receiver.Accept(spike.Envelope!.Value, CurrentTick, out var status);
        Record("Substrate", spike.Envelope.Value.Source, -1, "envelope-v3", spike.Target,
            !status.StartsWith("Rejected", StringComparison.Ordinal), "", "", $"correlation={spike.Envelope.Value.Correlation};{status}");
        if (batch.Length == 0) return;
        Array.Clear(_neurons[spike.Target].Memory, receiver.Contract.ScratchAddress, receiver.Contract.ScratchLength);
        foreach (var envelope in batch)
        {
            // A bounded source group is delivered consecutively; cancellation is checked at scheduler boundaries.
            if (_forkInstructionsRemaining <= 0) throw new InvalidOperationException("Circuit trial instruction budget exhausted.");
            EnsureAuditCapacity(_circuitScope == null ? Options.InstructionBudget + 2 : 4);
            ExecuteSpike(spike with { Value = envelope.Payload, Envelope = envelope }, token);
        }
    }
    /// <summary>Copies all receiver state and observation records in deterministic target/correlation order.</summary>
    public CommunicationSnapshot CaptureCommunicationSnapshot() => new(1, CaptureProtocolSnapshot(),
        _receiversV3.OrderBy(p => p.Key).Select(p => p.Value.Snapshot()).ToArray(),
        _outputCorrelations.Where(c => c != 0).Select(ReadOutputObservations).ToArray(), _peakQueueOccupancy,
        _outputContract == null ? null : _outputContract with { Endpoints = _outputContract.Endpoints.ToArray() }, _executionInterruptions);

    /// <summary>Captures restorable state at a scheduler boundary; open publication transactions are excluded.</summary>
    public MachineCheckpoint CaptureCheckpoint() => new(CloneCheckpoint());
    internal NeuralMachine CloneCheckpoint()
    {
        if (_proposals.Count != 0 || _circuitScope != null) throw new InvalidOperationException("Checkpoint requires no open circuit transaction or active trial.");
        var copy = new NeuralMachine(Options) { CurrentTick = CurrentTick, _nextSequence = _nextSequence,
            _delivered = _delivered, _transmitted = _transmitted, _executed = _executed, _faults = _faults,
            _executionInterruptions = _executionInterruptions, _observationInterruptions = _observationInterruptions,
            _forgotten = _forgotten, _programWrites = _programWrites, _peakQueueOccupancy = _peakQueueOccupancy,
            _circuitLimits = _circuitLimits, _trainingVersion = _trainingVersion, _candidateAttempts = _candidateAttempts,
            _training = _training.Select(s => new CircuitTrainingCase(s.Inputs.ToArray(), s.ExpectedOutput)).ToArray() };
        foreach (var p in _localContracts) copy._localContracts.Add(p.Key, p.Value with { MutableBytes = p.Value.MutableBytes.ToArray(), OutgoingTargets = p.Value.OutgoingTargets.ToArray() });
        foreach (var p in _localCommits) copy._localCommits.Add(p.Key, p.Value);
        copy._multiStageOperations = _multiStageOperations;
        foreach (var p in _stagedPrograms) copy._stagedPrograms.Add(p.Key, p.Value.Select(s => new CircuitProgramReplacement(s.Target, s.Code.ToArray())).ToArray());
        copy._jointTraining = _jointTraining.Select(s => new JointCircuitTrainingCase(s.Inputs.ToArray(), s.ExpectedOutputs.ToArray())).ToArray();
        for (var i = 0; i < _neurons.Length; i++) copy._neurons[i] = _neurons[i].DeepClone();
        _stateVersions.CopyTo(copy._stateVersions, 0);
        copy._fabric = _fabric.DeepClone(_neurons.Length);
        foreach (var p in _inboxesV2) copy._inboxesV2.Add(p.Key, p.Value.DeepClone());
        CopyCommunicationTo(copy);
        foreach (var e in _queue.UnorderedItems.Select(p => p.Element)) copy._queue.Enqueue(e, (e.Tick, e.Sequence));
        foreach (var id in _activated) copy._activated.Add(id);
        copy._audit.AddRange(_audit); copy._circuitAudit.AddRange(_circuitAudit);
        if (Core.IsFrozen) copy.Core.Freeze();
        return copy;
    }
    private void CopyCommunicationTo(NeuralMachine copy, HashSet<int>? members = null)
    {
        foreach (var p in _receiversV3) if (members == null || members.Contains(p.Key)) copy._receiversV3.Add(p.Key, p.Value.DeepClone());
        if (_outputContract != null)
        {
            copy.ConfigureOutputObservation(_outputContract);
            copy._outputCorrelations = _outputCorrelations.ToArray();
            copy._outputRows = _outputRows.Select(row => row?.ToArray()!).ToArray();
            copy._observationFaults = _observationFaults;
            copy._observationInterruptions = _observationInterruptions;
        }
    }
}
