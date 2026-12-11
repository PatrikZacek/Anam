using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;
namespace Anam.Tests;

/// <summary>Public constructor mechanics and read-only baseline equivalence, not sealed scientific assertions.</summary>
internal static class Experiment006SynthesisTests
{
    public static int RunAll()
    {
        try
        {
            var assembler = new BytecodeAssembler(); var verifier = new BytecodeVerifier();
            verifier.Verify(Experiment006SynthesisScaffold.Frame());
            verifier.Verify(assembler.Assemble(Experiment006SynthesisScaffold.Learner(6006), 4096));
            Check(!Experiment006Task.TrainingPairs.Intersect(Experiment006Task.EvaluationPairs).Any(), "raw training/evaluation separation");
            foreach (var mask in new byte[] { 8, 14, 6, 9 })
                Check(Experiment006Task.EvaluationPairs.Select(p => Experiment006Task.Expected(mask, p.X, p.Y)).Distinct().Count() == 2, "both outcomes in every held-out family");

            var first = Probe(); var second = Probe();
            Check(JsonSerializer.Serialize(first) == JsonSerializer.Serialize(second), "VM constructor deterministic replay");
            var baseline = Experiment006SearchBaseline.Candidates(6006).Take(8).Select(Convert.ToHexString).ToArray();
            Check(first.Select(a => a.CandidateHex).SequenceEqual(baseline), "independent host baseline matches VM draws, never supplies them");
            Check(first.Select(a => Experiment006SynthesisScaffold.Structure(Convert.FromHexString(a.CandidateHex))).Distinct().Count() > 1,
                "operation/operand/branch edits rather than constants only");
            Check(first.All(a => a.Author == 3 && a.ExposedScore == 0 && !a.Committed), "no-feedback control and author provenance");
            Console.WriteLine("PASS Experiment 006C mechanics: generic VM byte construction, multiple structures, exact independent baseline vocabulary/order, frozen Core, disjoint public evaluation and replay");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("FAIL Experiment 006C mechanics: " + ex); return 1; }
    }

    private static CircuitAttempt[] Probe()
    {
        var m = Experiment006SynthesisRunner.Initialize(6006, "no-feedback");
        Check(m.Core.IsFrozen, "Core frozen before training");
        m.Environment.SetCircuitTraining(Experiment006Task.Training(14));
        for (ushort epoch = 1; epoch <= 8; epoch++) Experiment006CircuitFixture.Activate(m, 0, epoch);
        Check(m.GetStatistics().Faults == 0, "constructor itself has no faults; candidate faults are separate");
        var attempts = m.ReadCircuitAudit().ToArray();
        Check(attempts.Length == 8, "eight bounded VM proposals");
        Check(attempts.All(a => m.ReadAudit().Any(e => e.Operation == "stage" && e.After == a.CandidateHex)), "candidate bytes were staged by VM instructions");
        return attempts;
    }
    private static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
}
