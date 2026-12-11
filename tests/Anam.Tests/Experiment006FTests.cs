using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;
namespace Anam.Tests;

/// <summary>Preconfirmatory mechanics checks on a synthetic projection task, without rewarded search.</summary>
internal static class Experiment006FTests
{
    public static int RunAll()
    {
        try
        {
            foreach (var seed in new[] { 1, 12345, 65535 })
            foreach (var strategy in new[] { "novelty", "reuse", "semantic" })
            foreach (var retention in new[] { false, true })
            {
                var machine = Experiment006FNetwork.Create(strategy, seed, "no-feedback", retention);
                var trace = new Experiment006ECaseRunner().Run(machine, "engineering", "no-feedback", strategy, seed, 5, default);
                Check(trace.Evidence.Attempts.Length == 256 && trace.Evidence.Summary.Metrics.LiveFaults == 0, "bounded execution");
                Check(trace.Analysis.ProvenanceVerified, "fragment provenance");
                _ = Experiment006FAudit.Measure(trace, true, retention, default);
                Check(trace.Evidence.Attempts.All(a => !a.Committed && a.ExposedScore == 0), "feedback isolation");
                foreach (var origin in trace.Origins)
                {
                    var ram = Convert.FromHexString(origin.AuthorRam);
                    for (var slot = 0; slot < 7; slot++)
                    {
                        var w = (seed + origin.Candidate * 0x9e37 + slot * 0x7f4b + 0xb529) & 65535;
                        Check(ram[164 + slot] == (((w & 255) + (w >> 8)) & 255) % 149, "counter mapping including episode 256");
                    }
                    Check(ram[205] <= 2 && ram[206] < 2, "archive bounds");
                    if (ram[205] == 2) Check(!ram.AsSpan(135, 8).SequenceEqual(ram.AsSpan(151, 8)), "distinct observations");
                    Check(origin.ConstructionInstructionOffsets.Length == 12, "VM-authored bytes");
                }
                var replay = new Experiment006ECaseRunner().Run(Experiment006FNetwork.Create(strategy, seed, "no-feedback", retention), "engineering", "no-feedback", strategy, seed, 5, default);
                Check(JsonSerializer.Serialize(trace) == JsonSerializer.Serialize(replay), "fresh-machine exact replay");
                Console.WriteLine($"PASS 006F counter/retention mechanics {seed}/{strategy}/{retention}; code={trace.Analysis.LearnerCodeBytes}");
            }
            Check(Experiment006FScaffold.Compile("systematic", 12345).SequenceEqual(Experiment006DScaffold.Compile("systematic", 12345)), "unchanged enumeration");
            var streams = new List<Experiment006ECaseTrace>();
            foreach (var condition in new[] { "full", "no-memory", "no-recombination", "no-novelty", "aggregate-only", "no-code", "no-structure", "no-feedback", "teacher-only" })
            {
                var trace = new Experiment006ECaseRunner().Run(Experiment006FNetwork.Create("semantic", 12345, condition),
                    "engineering", condition, "semantic", 12345, 5, default);
                _ = Experiment006FAudit.Measure(trace, true, false, default);
                streams.Add(trace);
            }
            Check(streams[1].Evidence.Attempts.Select(a=>a.CandidateSha256).SequenceEqual(streams[4].Evidence.Attempts.Select(a=>a.CandidateSha256)), "empty archive information match");
            foreach (var fitness in new[] { false, true })
            {
                var trace = new Experiment006ECaseRunner().Run(Experiment006FNetwork.Create("semantic", 12345, "full", fitness),
                    "engineering", "full", "semantic", 12345, 5, default);
                _ = Experiment006FAudit.Measure(trace, true, fitness, default);
            }
            var space = new Experiment006FProgramSpace().Run();
            Console.WriteLine("006F frame bytes=" + Experiment006SynthesisScaffold.Frame().Length + "; representation=" + JsonSerializer.Serialize(space.Proofs));
            Check(space.Proofs.All(p => p.Representable), "primary and secondary representability");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("FAIL 006F engineering: " + ex); return 1; }
    }
    private static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
}
