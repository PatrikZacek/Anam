namespace Anam.Engine;
public sealed partial class NeuralMachine
{
    private readonly Dictionary<int, LocalPlasticityContract> _localContracts = [];
    private readonly Dictionary<int, int> _localCommits = [];
    internal void ConfigureLocalPlasticity(LocalPlasticityContract contract)
    {
        ValidateId(contract.Owner);
        if (!Options.LocalPlasticityV1 || _localContracts.ContainsKey(contract.Owner) || contract.MaximumCommits < 1 ||
            contract.MutableBytes.Any(i => i < 0 || i >= _neurons[contract.Owner].Program.Length) ||
            contract.OutgoingTargets.Any(i => i < 0 || i >= _neurons.Length || i == contract.Owner))
            throw new ArgumentException("Invalid local plasticity contract.");
        _localContracts.Add(contract.Owner, contract with { MutableBytes = contract.MutableBytes.ToArray(), OutgoingTargets = contract.OutgoingTargets.ToArray() });
    }
    private bool ValidateLocalCommit(int owner, byte[] candidate)
    {
        if (!Options.LocalPlasticityV1) return true;
        if (!_localContracts.TryGetValue(owner, out var c) || !c.CodeEnabled || _localCommits.GetValueOrDefault(owner) >= c.MaximumCommits) return false;
        var old = _neurons[owner].Program;
        if (old.Length != candidate.Length) return false;
        for (int i = 0; i < old.Length; i++) if (old[i] != candidate[i] && !c.MutableBytes.Contains(i)) return false;
        for (int pc = 0; pc < candidate.Length; pc += BytecodeVerifier.Width((OpCode)candidate[pc]))
            if (ForbiddenLocalOpcode((OpCode)candidate[pc])) return false;
        if (!old.SequenceEqual(candidate)) _localCommits[owner] = _localCommits.GetValueOrDefault(owner) + 1;
        return true;
    }
    internal static bool ForbiddenLocalOpcode(OpCode op) => op is OpCode.Trial or OpCode.Recruit or OpCode.WriteImmediate or
        OpCode.CircuitBegin or OpCode.CircuitTrial or OpCode.CircuitCommit or OpCode.CircuitAbort or OpCode.ReadCorrelation;
    /// <summary>Copies permission and commit counters for deterministic diagnostics.</summary>
    public object ReadLocalPlasticityState() => _localContracts.OrderBy(p => p.Key).Select(p => new {
        Contract = p.Value with { MutableBytes = p.Value.MutableBytes.ToArray(), OutgoingTargets = p.Value.OutgoingTargets.ToArray() },
        Commits = _localCommits.GetValueOrDefault(p.Key) }).ToArray();
    /// <summary>Creates a disconnected, quiescent causal test clone; never edits the live machine.</summary>
    public NeuralMachine CreateLocalIntervention(bool clearState = false, IReadOnlyDictionary<int, byte[]>? programs = null,
        IReadOnlyList<SynapseStateSnapshot>? synapses = null, int? cutSource = null, int? removeNeuron = null, int[]? preservedMemoryAddresses = null)
    {
        if (!Options.LocalPlasticityV1 || _queue.Count != 0) throw new InvalidOperationException("Local intervention requires a quiescent local fixture.");
        var copy = CloneCheckpoint();
        if (clearState) {
            foreach (var n in copy._neurons) { var saved = (preservedMemoryAddresses ?? []).Select(a => (Address:a, Value:n.Memory[a])).ToArray(); Array.Clear(n.Memory); foreach (var entry in saved) n.Memory[entry.Address] = entry.Value; n.Candidate = null; n.SavedProgram = null; }
            copy._inboxesV2.Clear();
        }
        if (programs != null) foreach (var p in programs) { copy._verifier.Verify(p.Value); copy._neurons[p.Key].ReplaceProgram(p.Value); }
        if (synapses != null) { copy._fabric = new SynapticFabric(Options.NeuronCount); foreach (var s in synapses) copy._fabric.Set(s.Source,s.Target,s.StoredStrength, s.LastUpdatedTick); }
        if (cutSource is int source) foreach (var s in copy._fabric.Outgoing(source).ToArray()) copy._fabric.Set(source,s.Target,0,CurrentTick);
        if (removeNeuron is int id) copy._neurons[id].ReplaceProgram([(byte)OpCode.Halt]);
        return copy;
    }
}

