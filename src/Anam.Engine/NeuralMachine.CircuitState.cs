using System.Security.Cryptography;
using System.Text.Json;
namespace Anam.Engine;

public sealed partial class NeuralMachine
{
    private readonly long[] _stateVersions;
    private HashSet<int>? _circuitScope;
    private CircuitTrialLimits? _circuitLimits;
    private CircuitTrainingCase[] _training = [];
    private JointCircuitTrainingCase[] _jointTraining = [];
    private long _trainingVersion;
    private readonly Dictionary<int, CircuitProposal> _proposals = [];
    private readonly List<CircuitAttempt> _circuitAudit = [];
    private int _candidateAttempts;
    private CancellationToken _activeCancellation;
    private int _forkInstructionsRemaining = int.MaxValue;
    private int _forkEventsRemaining = int.MaxValue;
    private long _forkEventsProcessed;

    /// <summary>Detached complete transaction evidence, bounded by the configured candidate count.</summary>
    public IReadOnlyList<CircuitAttempt> ReadCircuitAudit() => _circuitAudit.ToArray();

    /// <summary>Copies all state affecting a specified circuit, including incident edges and pending events.</summary>
    public CircuitStateSnapshot CaptureCircuitState(params int[] members)
    {
        if (members.Length == 0 || members.Length > 8 || members.Distinct().Count() != members.Length)
            throw new ArgumentException("Circuit needs one to eight distinct members.");
        foreach (var id in members) ValidateId(id);
        var ids = members.Order().ToArray(); var set = ids.ToHashSet();
        var snapshot = CaptureProtocolSnapshot();
        return new(ids, ids.Select(id => _stateVersions[id]).ToArray(),
            ids.Select(id => {
                var n = _neurons[id];
                return new NeuronStateSnapshot(id, Convert.ToHexString(n.Program), Convert.ToHexString(n.Memory),
                    n.Candidate == null ? null : Convert.ToHexString(n.Candidate),
                    n.SavedProgram == null ? null : Convert.ToHexString(n.SavedProgram), n.Pinned, n.LastActivityTick);
            }).ToArray(),
            snapshot.Machine.Synapses.Where(s => set.Contains(s.Source) || set.Contains(s.Target)).ToArray(),
            snapshot.Machine.PendingEvents.Where(e => set.Contains(e.Target)).ToArray(),
            snapshot.Inboxes.Where(i => set.Contains(i.Target)).ToArray(),
            snapshot.PendingEnvelopes.Where(e => set.Contains(e.Target)).ToArray())
            { ConcurrentReceivers = Options.CorrelationProtocolVersion == 3 ? _receiversV3.Where(p => set.Contains(p.Key)).OrderBy(p => p.Key).Select(p => p.Value.Snapshot()).ToArray() : null };
    }

    private static string Hash<T>(T state) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(state)));

    internal void ConfigureCircuitTrials(CircuitTrialLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        limits.Validate(Options.NeuronCount);
        if (Options.CorrelationProtocolVersion == 3 && limits.ContractVersion != 4) throw new ArgumentException("V3 trials require contract 4.");
        if (limits.BehaviorVersion != 0 && limits.BehaviorAddress + limits.BehaviorBytes > Options.MemoryBytes)
            throw new ArgumentOutOfRangeException(nameof(limits));
        if (!Options.SpikeProtocolV2 || !Options.GeneralizedEditingEnabled || Options.MemoryBytes < 4 ||
            Options.FrozenProgramsAndSynapses || Options.DecayPerTick != 0 || Options.ReinforcementPerSpike != 0 ||
            _circuitLimits != null)
            throw new InvalidOperationException("Circuit hardware requires explicit v2 editing, zero implicit plasticity and one-time configuration.");
        if (limits.ContractVersion == 4)
        {
            if (_outputContract == null) ConfigureOutputObservation(new() { Endpoints = limits.OutputEndpoints!, Capacity = limits.MaximumOutputs });
            else if (!_outputContract.Endpoints.SequenceEqual(limits.OutputEndpoints!)) throw new ArgumentException("Output mapping mismatch.");
        }
        _circuitLimits = limits with { OutputEndpoints = limits.OutputEndpoints?.ToArray() };
    }

    internal void SetJointCircuitTraining(IReadOnlyList<JointCircuitTrainingCase> samples)
    {
        if (_circuitLimits is not { ContractVersion: 4 } limits || samples.Count < 1 || samples.Count > limits.MaximumOutputs ||
            samples.Any(s => s.ExpectedOutputs.Length != limits.OutputEndpoints!.Length || s.Inputs.Any(i => limits.OutputEndpoints.Contains((int)i.Target))))
            throw new ArgumentException("Invalid joint training contract or samples.");
        SetCircuitTrainingCore(samples.Select(s => new CircuitTrainingCase(s.Inputs, 0)).ToArray());
        _jointTraining = samples.Select(s => new JointCircuitTrainingCase(s.Inputs.ToArray(), s.ExpectedOutputs.ToArray())).ToArray();
    }

    internal void SetCircuitTraining(IReadOnlyList<CircuitTrainingCase> samples)
    {
        if (_circuitLimits?.ContractVersion == 4) throw new InvalidOperationException("Joint contract requires joint samples.");
        SetCircuitTrainingCore(samples);
    }

    private void SetCircuitTrainingCore(IReadOnlyList<CircuitTrainingCase> samples)
    {
        var limits = _circuitLimits ?? throw new InvalidOperationException("Circuit hardware not configured.");
        if (samples.Count is < 1 || samples.Count > limits.MaximumOutputs)
            throw new ArgumentOutOfRangeException(nameof(samples));
        var copy = new List<CircuitTrainingCase>();
        foreach (var sample in samples)
        {
            if (sample.Inputs.Length is < 1 || sample.Inputs.Length > limits.MaximumNeurons ||
                sample.Inputs.Select(i => i.Target).Distinct().Count() != sample.Inputs.Length ||
                sample.Inputs.Any(i => i.Target >= _neurons.Length || i.Target == limits.OutputNeuron))
                throw new ArgumentException("Malformed public training inputs.");
            copy.Add(new(sample.Inputs.Select(i => i with { }).ToArray(), sample.ExpectedOutput));
        }
        if (_trainingVersion == long.MaxValue) throw new InvalidOperationException("Training version exhausted.");
        _training = copy.ToArray(); _trainingVersion++;
    }

    private NeuralMachine ForkCircuit(int[] members, CircuitTrialLimits limits)
    {
        var set = members.ToHashSet();
        var fork = new NeuralMachine(Options with
        {
            MaximumPendingEvents = Math.Min(Options.MaximumPendingEvents, limits.MaximumPendingEvents),
            MaximumEventsPerRun = Math.Min(Options.MaximumEventsPerRun, limits.MaximumEvents),
            MaximumAuditRecords = limits.MaximumAuditRecords, AuditEnabled = true
        });
        fork.CurrentTick = CurrentTick; fork._nextSequence = _nextSequence;
        fork._circuitScope = set;
        foreach (var id in members)
        {
            fork._neurons[id] = _neurons[id].DeepClone();
            fork._stateVersions[id] = _stateVersions[id];
            if (_inboxesV2.TryGetValue(id, out var inbox)) fork._inboxesV2[id] = inbox.DeepClone();
            if (_activated.Contains(id)) fork._activated.Add(id);
        }
        fork._fabric = _fabric.DeepClone(Options.NeuronCount, set);
        // General-purpose cloning includes the exact queued metadata; proposals currently require quiescence.
        foreach (var e in _queue.UnorderedItems.Select(e => e.Element).Where(e => set.Contains(e.Target)))
            fork._queue.Enqueue(e, (e.Tick, e.Sequence));
        CopyCommunicationTo(fork, set);
        fork.Core.Freeze();
        return fork;
    }

    private void ApplyCircuitEdits(CircuitProposal proposal)
    {
        var programs = proposal.Replacements ?? (proposal.ProgramTarget == 255 ? [] : new[] { new CircuitProgramReplacement(proposal.ProgramTarget, proposal.Code) });
        foreach (var program in programs)
        {
            _neurons[program.Target].Install(program.Code, _neurons[program.Target].Pinned, CurrentTick);
            _inboxesV2.Remove(program.Target); _stateVersions[program.Target]++;
        }
        foreach (var edge in proposal.Links)
        {
            _fabric.Set(edge.Source, edge.Target, edge.Strength / 255f, CurrentTick);
            _stateVersions[edge.Source]++; _stateVersions[edge.Target]++;
        }
    }
}
