using System.Security.Cryptography;
using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Bounded mechanical generator coverage, run without correctness feedback.</summary>
public sealed class Experiment006DGenerationProbe
{
    /// <summary>Runs 256 resumable VM activations, including the byte-counter carry boundary.</summary>
    public Experiment006DGenerationReport Run(string strategy, int seed, CancellationToken token = default)
    {
        var m = Experiment006DNetwork.Create(strategy, seed, "no-feedback");
        var sha = Convert.ToHexString(SHA256.HashData(m.ReadProgram(3)));
        m.Environment.SetCircuitTraining(Experiment006Task.Training(14));
        for (ushort epoch = 1; epoch <= 37; epoch++) Experiment006CircuitFixture.Activate(m, 0, epoch, token: token);
        var saved = m.ReadMemory(3);
        // No host state repair: the next event resumes from neuron RAM with registers freshly cleared.
        for (ushort epoch = 38; epoch <= 256; epoch++) Experiment006CircuitFixture.Activate(m, 0, epoch, token: token);
        var ram = m.ReadMemory(3); var attempts = m.ReadCircuitAudit();
        var matches = strategy != "systematic" || attempts.Select(a => a.CandidateHex).SequenceEqual(
            Enumerable.Range(0, 256).Select(i => Convert.ToHexString(Experiment006DGrammar.Program(Experiment006DTraversalBaseline.Tokens(seed, i)))));
        var unique = attempts.Select(a => a.CandidateSha256).Distinct().Count();
        var structures = attempts.Where(a => a.ExecutionValid).Select(a => Experiment006SynthesisScaffold.Structure(Convert.FromHexString(a.CandidateHex))).Distinct().Count();
        return new(strategy, seed, 256, ram[238] + 256 * ram[239], attempts.Count, unique, structures,
            ram[240] + 256 * ram[241], matches, m.GetStatistics().Faults == 0,
            saved[216] == 37 && saved[217] == 0 && ram[216] == 0 && ram[217] == 1, sha);
    }
}
