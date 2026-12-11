using System.Security.Cryptography;
namespace Anam.Engine;

public sealed partial class NeuralMachine
{
    private readonly Dictionary<int, CircuitProgramReplacement[]> _stagedPrograms = [];
    private int _multiStageOperations;

    private static CircuitProgramEvidence Evidence(CircuitProgramReplacement program) => new(program.Target,
        Convert.ToHexString(program.Code), Convert.ToHexString(SHA256.HashData(program.Code)));

    /// <summary>Returns detached, deterministically ordered staging evidence, not a VM-visible channel.</summary>
    public CircuitPublicationSnapshot CapturePublicationSnapshot() => new(1, _multiStageOperations,
        _stagedPrograms.OrderBy(p => p.Key).Select(p => new CircuitStagingSnapshot(p.Key,
            p.Value.OrderBy(s => s.Target).Select(Evidence).ToArray())).ToArray());

    private int PublicationOwners => _stagedPrograms.Keys.Concat(_proposals.Keys).Distinct().Count();

    private byte StageCircuitProgram(int author, int pc, byte[] descriptor)
    {
        var limits = _circuitLimits!;
        try
        {
            if (limits.MultiProgramVersion != 1 || descriptor.Length != 3 || descriptor[1] != 0)
                throw new FormatException("Multi-program staging version/descriptor.");
            if (_multiStageOperations >= limits.MaximumCandidates * limits.MaximumStagedPrograms)
                throw new FormatException("Multi-program stage operation budget.");
            _multiStageOperations++;
            if (_proposals.ContainsKey(author)) throw new FormatException("Abort prepared proposal before restaging.");
            if (!_stagedPrograms.ContainsKey(author) && PublicationOwners >= limits.MaximumOpenProposals)
                throw new FormatException("Publication owner capacity.");
            var target = descriptor[2];
            var candidate = _neurons[author].Candidate;
            if (target >= _neurons.Length || target == author || candidate == null || candidate.Length < 1 || candidate.Length > limits.MaximumProgramBytes)
                throw new FormatException("Staged target or program length.");
            _verifier.Verify(candidate);
            if (!Options.SelfModificationEnabled && !_neurons[target].Program.SequenceEqual(candidate))
                throw new FormatException("Code modification disabled.");
            var previous = _stagedPrograms.GetValueOrDefault(author) ?? [];
            if (previous.Any(p => p.Target == target) || previous.Length >= limits.MaximumStagedPrograms ||
                previous.Sum(p => p.Code.Length) + candidate.Length > limits.MaximumStagedBytes)
                throw new FormatException("Duplicate target or staged program/byte capacity.");
            // Reserve all configured staging owners and publication copies, not just the current candidate.
            if (PublicationStorageBudget(limits) > limits.MaximumMemoryBytes)
                throw new FormatException("Multi-program staging memory budget.");
            var program = new CircuitProgramReplacement(target, candidate.ToArray());
            var next = previous.Append(program).ToArray();
            EnsureAuditCapacity(1);
            Record("Neuron", author, pc, "circuit-stage-v2", target, true, "", Convert.ToHexString(program.Code),
                $"slot={previous.Length};bytes={program.Code.Length};owned immutable copy");
            _stagedPrograms[author] = next;
            _neurons[author].Candidate = null;
            return 1;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            DiscardMultiProgramWork(author, ex.Message);
            Record("Neuron", author, pc, "circuit-stage-v2", author, false, "", "", ex.Message);
            return 0;
        }
    }

    private static long PublicationStorageBudget(CircuitTrialLimits limits) => limits.MultiProgramVersion == 0 ? 0 :
        4L + limits.MaximumOpenProposals * (4L + limits.MaximumStagedPrograms * 8L + limits.MaximumStagedBytes) * 3;

    private byte[] ParseMultiProgramDescriptor(int author, byte[] descriptor, out CircuitProgramReplacement[] replacements)
    {
        var limits = _circuitLimits!;
        if (limits.MultiProgramVersion != 1 || descriptor.Length < 7 || descriptor[0] != 2 || descriptor[1] != 1)
            throw new FormatException("Multi-program prepare version/descriptor.");
        if (!_stagedPrograms.Remove(author, out var staged)) throw new FormatException("No staged program set.");
        var count = descriptor[2];
        if (count < 1 || count > limits.MaximumNeurons || descriptor.Length < count + 5) throw new FormatException("Multi-program member count.");
        var programs = descriptor[3 + count];
        if (programs < 1 || programs > limits.MaximumStagedPrograms || programs != staged.Length || descriptor.Length < count + programs + 5)
            throw new FormatException("Multi-program target count or truncated set.");
        var targets = descriptor.AsSpan(4 + count, programs).ToArray();
        var members = descriptor.AsSpan(3, count).ToArray();
        if (targets.Distinct().Count() != targets.Length || targets.Any(id => !members.Contains(id) || !staged.Any(p => p.Target == id)))
            throw new FormatException("Multi-program target missing, duplicated or outside circuit.");
        var edgeCount = descriptor[4 + count + programs];
        if (descriptor.Length != count + programs + 5 + 3 * edgeCount) throw new FormatException("Multi-program edge count/truncation.");
        replacements = staged.OrderBy(p => p.Target).ToArray();
        // Reuse the legacy closed-circuit validation path, preserving the original v2 descriptor in provenance.
        return new byte[] { 1, count }.Concat(members).Concat(new byte[] { 255, edgeCount })
            .Concat(descriptor.Skip(count + programs + 5)).ToArray();
    }

    private void DiscardMultiProgramWork(int author, string reason)
    {
        if (_circuitLimits?.MultiProgramVersion != 1) return;
        _stagedPrograms.Remove(author);
        _neurons[author].Candidate = null;
        ClearBehaviorResponse(author);
        if (_proposals.Remove(author, out var proposal))
            _circuitAudit[proposal.AuditIndex] = _circuitAudit[proposal.AuditIndex] with { Status = reason };
    }
}
