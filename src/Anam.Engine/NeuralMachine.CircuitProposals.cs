namespace Anam.Engine;

public sealed partial class NeuralMachine
{
    private byte BeginCircuit(int author, int pc, byte address, byte length)
    {
        ClearBehaviorResponse(author);
        var limits = _circuitLimits;
        if (limits == null || !Core.IsFrozen || _circuitScope != null) return 0;
        _activeCancellation.ThrowIfCancellationRequested();
        var rawDescriptor = address + length <= _neurons[author].Memory.Length ? _neurons[author].Memory.AsSpan(address, length).ToArray() : [];
        if (rawDescriptor.Length >= 2 && rawDescriptor[0] == 2 && rawDescriptor[1] == 0)
            return StageCircuitProgram(author, pc, rawDescriptor);
        _proposals.Remove(author);
        if (_candidateAttempts >= limits.MaximumCandidates) {
            DiscardMultiProgramWork(author, "Candidate count exhausted");
            Record("Neuron", author, pc, "circuit-budget", author, false, "", "", "Candidate count exhausted"); return 0;
        }
        _candidateAttempts++;
        var candidate = rawDescriptor.Length > 0 && rawDescriptor[0] == 2 ? [] : _neurons[author].Candidate?.ToArray() ?? [];
        var descriptor = rawDescriptor;
        CircuitProgramReplacement[]? replacements = null;
        var index = _circuitAudit.Count;
        _circuitAudit.Add(new(_candidateAttempts, author, pc, Convert.ToHexString(descriptor),
            Convert.ToHexString(candidate), Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(candidate)), "", null, "Invalid", false, 0, 0, false, 0, 0, "", "", []));
        try
        {
            if (descriptor.Length > 0 && descriptor[0] == 2)
                descriptor = ParseMultiProgramDescriptor(author, descriptor, out replacements);
            else if (_stagedPrograms.ContainsKey(author)) throw new FormatException("Abort staged program set before legacy prepare.");
            if (limits.MultiProgramVersion == 1 && PublicationOwners >= limits.MaximumOpenProposals) throw new FormatException("Publication owner capacity.");
            if (_proposals.Count >= limits.MaximumOpenProposals) throw new FormatException("Open proposal budget.");
            if (descriptor.Length < 5 || descriptor[0] != 1) throw new FormatException("Descriptor version/truncation.");
            var count = descriptor[1];
            if (count < 1 || count > limits.MaximumNeurons || descriptor.Length < count + 4) throw new FormatException("Member count/truncation.");
            var members = descriptor.AsSpan(2, count).ToArray().Select(b => (int)b).ToArray();
            if (members.Distinct().Count() != count || members.Contains(author) || members.Any(id => id >= _neurons.Length) ||
                (!members.Contains(limits.OutputNeuron) || (limits.OutputEndpoints?.Any(id => !members.Contains(id)) ?? false))) throw new FormatException("Members must be distinct, exclude author, and include designated output.");
            var target = descriptor[2 + count]; var edgeCount = descriptor[3 + count];
            if (edgeCount > limits.MaximumLinks || descriptor.Length != count + 4 + 3 * edgeCount)
                throw new FormatException("Edge count/truncated descriptor.");
            if (target != 255 && (!members.Contains(target) || candidate.Length < 1 || candidate.Length > limits.MaximumProgramBytes))
                throw new FormatException("Candidate target/length.");
            if (target != 255) _verifier.Verify(candidate);
            if (target != 255 && !Options.SelfModificationEnabled && !_neurons[target].Program.SequenceEqual(candidate))
                throw new FormatException("Code modification disabled.");
            var edges = new List<CircuitLinkEdit>();
            for (var i = count + 4; i < descriptor.Length; i += 3)
            {
                var edge = new CircuitLinkEdit(descriptor[i], descriptor[i + 1], descriptor[i + 2]);
                if (!members.Contains(edge.Source) || !members.Contains(edge.Target) || edge.Source == edge.Target ||
                    Math.Abs(edge.Source - edge.Target) > Options.RecruitmentRadius ||
                    edge.Strength != 0 && edge.Strength / 255f <= Options.PruneThreshold ||
                    edges.Any(e => e.Source == edge.Source && e.Target == edge.Target))
                    throw new FormatException("Malformed or duplicate edge edit.");
                var existing = _fabric.Outgoing(edge.Source).FirstOrDefault(e => e.Target == edge.Target);
                if (!Options.StructuralPlasticityEnabled && (existing?.StoredStrength ?? 0) != edge.Strength / 255f)
                    throw new FormatException("Structural plasticity disabled.");
                edges.Add(edge);
            }
            var state = CaptureCircuitState(members);
            if (state.ConcurrentReceivers?.Any(r => r.Slots.Length != 0) == true) throw new FormatException("V3 proposal requires cleaned correlation state.");
            if (state.PendingEvents.Length != 0) throw new FormatException("Snapshot circuit must be quiescent.");
            if (state.IncidentLinks.Any(e => !members.Contains(e.Source) || !members.Contains(e.Target)))
                throw new FormatException("Snapshot circuit has boundary-crossing edges.");
            var codeBytes = members.Sum(id => _neurons[id].Program.Length + (_neurons[id].Candidate?.Length ?? 0) + (_neurons[id].SavedProgram?.Length ?? 0));
            var communicationBytes = _receiversV3.Values.Sum(r => 48L + r.Contract.Sources.Length + r.Contract.Capacity * (13L + r.Contract.Sources.Length)) +
                (Options.CorrelationProtocolVersion == 3 ? 120L : 0L) +
                (Options.CorrelationProtocolVersion == 3 || _outputContract != null ? 20L : 0L) +
                (_outputContract == null ? 0 : 16L + 4L * _outputContract.Endpoints.Length + _outputContract.Capacity * (2L + 10L * _outputContract.Endpoints.Length));
            var logicalBytes = PublicationStorageBudget(limits) + 2L * (replacements?.Sum(p => p.Code.Length) ?? 0) + 2 * communicationBytes + 2L * (Options.NeuronCount * Options.MemoryBytes + codeBytes + count * 266L +
                limits.MaximumPendingEvents * 40L + limits.MaximumLinks * 24L + candidate.Length) + _fabric.Count * 24L + Options.NeuronCount * 8L;
            if (logicalBytes > limits.MaximumMemoryBytes) throw new FormatException("Snapshot/fork memory budget.");
            var hash = Hash(state);
            var proposal = new CircuitProposal
            {
                AuditIndex = index, Members = members, ProgramTarget = target, Code = candidate, Links = edges.ToArray(), Replacements = replacements,
                BaseHash = hash, TrainingVersion = _trainingVersion, BaseMachine = ForkCircuit(members, limits)
            };
            var prospective = proposal.BaseMachine._fabric.DeepClone(Options.NeuronCount);
            foreach (var e in edges) prospective.Set(e.Source, e.Target, e.Strength / 255f, CurrentTick);
            if (prospective.Count > limits.MaximumLinks || _fabric.Count - state.IncidentLinks.Length + prospective.Count > Options.MaximumSynapses)
                throw new FormatException("Resulting link budget.");
            _proposals[author] = proposal;
            _circuitAudit[index] = _circuitAudit[index] with { Base = state, BaseSha256 = hash, Status = "Prepared", Programs = replacements?.Select(Evidence).ToArray() };
            Record("Neuron", author, pc, "circuit-prepare", target, true, hash, Convert.ToHexString(candidate),
                $"proposal={_candidateAttempts};descriptor={Convert.ToHexString(descriptor)}");
            return 1;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            DiscardMultiProgramWork(author, ex.Message);
            _circuitAudit[index] = _circuitAudit[index] with { Status = ex.Message };
            Record("Neuron", author, pc, "circuit-prepare", author, false, "", "", ex.Message);
            return 0;
        }
    }

    private byte CommitCircuit(int author, int pc)
    {
        if (!_proposals.Remove(author, out var p)) return 0;
        _activeCancellation.ThrowIfCancellationRequested();
        var reason = !p.TrialValid ? "No valid trial" :
            p.TrainingVersion != _trainingVersion ? "Training version conflict" :
            Hash(CaptureCircuitState(p.Members)) != p.BaseHash ? "Circuit snapshot conflict" : null;
        if (reason != null)
        {
            _circuitAudit[p.AuditIndex] = _circuitAudit[p.AuditIndex] with { Status = reason };
            Record("Neuron", author, pc, "circuit-commit", p.ProgramTarget, false, p.BaseHash, "", reason);
            return 0;
        }
        // Allocate/validate all replacement objects before publication; no callbacks or allocation during the swap.
        var replacement = (Neuron[])_neurons.Clone();
        var fabric = _fabric.DeepClone(Options.NeuronCount);
        var inboxes = new Dictionary<int, SpikeInboxV2>(_inboxesV2);
        var programs = p.Replacements ?? (p.ProgramTarget == 255 ? [] : new[] { new CircuitProgramReplacement(p.ProgramTarget, p.Code) });
        foreach (var program in programs)
        {
            var id = program.Target;
            replacement[id] = _neurons[id].DeepClone();
            replacement[id].Install(program.Code, _neurons[id].Pinned, CurrentTick);
            inboxes.Remove(id);
        }
        foreach (var edge in p.Links) fabric.Set(edge.Source, edge.Target, edge.Strength / 255f, CurrentTick);
        if (fabric.Count > Options.MaximumSynapses)
        {
            _circuitAudit[p.AuditIndex] = _circuitAudit[p.AuditIndex] with { Status = "Live link budget conflict" };
            Record("Neuron", author, pc, "circuit-commit", p.ProgramTarget, false, p.BaseHash, "", "Live link budget conflict"); return 0;
        }
        var committedAttempt = _circuitAudit[p.AuditIndex] with { Status = "Committed", Committed = true };
        EnsureAuditCapacity(1);
        _activeCancellation.ThrowIfCancellationRequested();
        Record("Neuron", author, pc, "circuit-commit", p.ProgramTarget, true, p.BaseHash, Convert.ToHexString(p.Code),
            $"proposal={_circuitAudit[p.AuditIndex].Number};descriptor={_circuitAudit[p.AuditIndex].DescriptorHex};atomic code+links;no trial RAM/queue/reward import");
        // Scheduler is single-threaded and author is outside the modified subgraph. Publication is unobservable midway.
        _neurons = replacement; _fabric = fabric; _inboxesV2 = inboxes;
        foreach (var id in p.Members) _stateVersions[id]++;
        _programWrites += programs.Length;
        _circuitAudit[p.AuditIndex] = committedAttempt;
        return 1;
    }

    private void AbortCircuit(int author, int pc)
    {
        if (_circuitLimits?.MultiProgramVersion == 1) { _stagedPrograms.Remove(author); _neurons[author].Candidate = null; }
        if (_proposals.Remove(author, out var p))
        {
            _circuitAudit[p.AuditIndex] = _circuitAudit[p.AuditIndex] with { Status = "Rejected by neuron" };
            Record("Neuron", author, pc, "circuit-abort", p.ProgramTarget, true, p.BaseHash, "", "No live circuit mutation");
        }
    }
}
