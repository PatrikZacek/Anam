using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;
namespace Anam.Tests;

/// <summary>006D grammar, versioned budgets, generator coverage and host-separation regression checks.</summary>
internal static class Experiment006DTests
{
    public static int RunAll()
    {
        try
        {
            var verifier = new BytecodeVerifier();
            var cells = Enumerable.Range(0, 149).Select(Experiment006DGrammar.Encode).Select(Convert.ToHexString).ToArray();
            Check(cells.Distinct().Count() == 149, "canonical cell encoding has no aliases");
            foreach (var token in Enumerable.Range(0, 149)) verifier.Verify(Experiment006DGrammar.Program(token, 0, 0));
            Check(Enumerable.Range(0, 10000).Select(i => string.Join(",", Experiment006DTraversalBaseline.Tokens(6006, i))).Distinct().Count() == 10000,
                "independent bijection crosses base-149 carry without duplicates");
            var state = 6006; var seen = new HashSet<int>();
            while (seen.Add(state)) state = (state + 0x9e37) & 65535;
            Check(seen.Count == 65536 && state == 6006, "Weyl draw recurrence has full 16-bit period");

            var a = new Experiment006DGenerationProbe().Run("systematic", 6006);
            Check(a.Evaluated == 256 && a.UniqueEvaluated == 256 && a.MatchesIndependentTraversal && a.NoLiveFaults && a.Resumable, "VM systematic coverage, independence and resume");
            var b = new Experiment006DGenerationProbe().Run("diversity", 6006);
            Check(b.Evaluated > 16 && b.UniqueEvaluated > 16 && b.NoLiveFaults && b.Resumable && b.RawGenerated <= 1024, "bounded diversity construction and state");
            var replay = new Experiment006DGenerationProbe().Run("diversity", 6006);
            Check(JsonSerializer.Serialize(b) == JsonSerializer.Serialize(replay), "diversity replay exact");
            // Analysis returns only proof flags/counts/digests; the frozen scaffold must be independent of its execution.
            var before = Experiment006DScaffold.Compile("systematic", 6006);
            var analysis = new Experiment006DProgramSpace().Run();
            Check(analysis.Proofs.All(p => p.Representable && p.VmHeldOutCorrect == 16), "all future families independently representable");
            Check(before.SequenceEqual(Experiment006DScaffold.Compile("systematic", 6006)), "analysis cannot change the learner library");
            Check(typeof(Experiment006DProof).GetProperties().All(p => p.PropertyType != typeof(byte[])), "no reference program in analysis result contract");

            var m = new NeuralMachine(Experiment006CircuitFixture.Options);
            try { m.Core.ConfigureCircuitTrials(new CircuitTrialLimits { MaximumCandidates = 256 }); throw new Exception("unversioned cap expansion"); }
            catch (ArgumentOutOfRangeException) { }
            m.Core.ConfigureCircuitTrials(new CircuitTrialLimits { ContractVersion = 2, MaximumCandidates = 256 });
            Check(Experiment006Task.EvaluationPairs.Count(p => (p.X > 127 ? 1 : 0) == Experiment006Task.Expected(14, p.X, p.Y)) == 12, "copy-left/OR arithmetic regression");
            Console.WriteLine($"PASS Experiment 006D: canonical grammar, full Weyl period, 256/256 unique VM traversal, diversity {b.UniqueEvaluated}/{b.Evaluated}, resume, host separation, expressibility and versioned caps");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("FAIL Experiment 006D: " + ex); return 1; }
    }
    private static void Check(bool condition, string detail) { if (!condition) throw new InvalidOperationException(detail); }
}
