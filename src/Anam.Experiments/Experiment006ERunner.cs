using System.Diagnostics;
using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Public and conditionally sealed experiment orchestration with streamed, bounded per-case evidence.</summary>
public sealed class Experiment006ERunner
{
    private static readonly (string Strategy, string Condition)[] Conditions =
        [("systematic","full"),("novelty","full"),("reuse","full"),("semantic","full"),
         ("semantic","no-memory"),("semantic","no-recombination"),("semantic","no-novelty"),
         ("semantic","no-mutation"),("semantic","aggregate-only"),
         ("semantic","no-code"),("semantic","no-structure"),("semantic","no-feedback"),("semantic","teacher-only")];

    /// <summary>Runs preregistered comparisons; sinks must serialize and release each case rather than retain it.</summary>
    public Experiment006DRunSummary Run(int seed, bool allowSealed, bool representable,
        Action<Experiment006ECaseTrace> caseSink, Action<Experiment006DBaselineTrace> baselineSink, CancellationToken token)
    {
        var cases = new List<Experiment006DCaseSummary>(); var baselines = new List<Experiment006DBaselineSummary>();
        var measurements = new List<Experiment006DMeasurement>();
        void Case(NeuralMachine machine, string phase, string strategy, string condition, int current, byte mask)
        {
            token.ThrowIfCancellationRequested();
            using var process = Process.GetCurrentProcess(); var cpu = process.TotalProcessorTime;
            var result = new Experiment006ECaseRunner().Run(machine, phase, condition, strategy, current, mask, token);
            var replay = new Experiment006ECaseRunner().Run(Experiment006ENetwork.Create(strategy, current, condition), phase, condition, strategy, current, mask, token);
            if (System.Text.Json.JsonSerializer.Serialize(result) != System.Text.Json.JsonSerializer.Serialize(replay) || !result.Analysis.ProvenanceVerified)
                throw new InvalidOperationException("Exact replay or fragment provenance failed; sealed gate remains closed.");
            result = result with { ExactReplayVerified = true };
            process.Refresh(); measurements.Add(new(phase, strategy + "/" + condition, current,
                (process.TotalProcessorTime - cpu).TotalMilliseconds, process.WorkingSet64));
            cases.Add(result.Evidence.Summary); caseSink(result);
        }
        void Baseline(string phase, int current, byte mask)
        {
            using var process = Process.GetCurrentProcess(); var cpu = process.TotalProcessorTime;
            var result = new Experiment006DConventionalSearch().Run(phase, current, mask, token);
            process.Refresh(); measurements.Add(new(phase, "host-baseline", current,
                (process.TotalProcessorTime - cpu).TotalMilliseconds, process.WorkingSet64));
            baselines.Add(result.Summary); baselineSink(result);
        }
        for (var offset = 0; offset < 3; offset++)
        {
            var current = seed + new[] { 0, 11005, 42997 }[offset];
            foreach (var (strategy, condition) in Conditions)
                Case(Experiment006ENetwork.Create(strategy, current, condition), "public", strategy, condition, current, 14);
            Baseline("public", current, 14);
        }
        var publicPassed = cases.Any(c => c.Condition == "full" && c.Strategy != "systematic" && c.Passed);
        var generated = 0; var sealedStatus = allowSealed ? "BLOCKED_BY_PUBLIC_GATE" : "NOT_RUN";
        if (allowSealed && publicPassed && representable)
        {
            // Initialize every sealed learner before any target-mask assignment.
            var frozen = Enumerable.Range(0, 4).Select(offset =>
                Conditions.Select(c => Experiment006ENetwork.Create(c.Strategy, seed + 100 + offset, c.Condition)).ToArray()).ToArray();
            if (frozen.SelectMany(x => x).Any(m => !m.Core.IsFrozen)) throw new InvalidOperationException("Unfrozen sealed learner.");
            byte[] masks = [8, 14, 6, 9];
            var random = new Random(seed ^ 0x006e);
            for (var i = masks.Length - 1; i > 0; i--) { var j = random.Next(i + 1); (masks[i], masks[j]) = (masks[j], masks[i]); }
            for (var task = 0; task < masks.Length; task++)
            {
                generated++;
                for (var c = 0; c < Conditions.Length; c++)
                {
                    Case(frozen[task][c], "sealed", Conditions[c].Strategy, Conditions[c].Condition, seed + 100 + task, masks[task]);
                    frozen[task][c] = null!; // Release completed audit buffers after their serialized record.
                }
                Baseline("sealed", seed + 100 + task, masks[task]);
            }
            sealedStatus = cases.Any(c => c.Phase == "sealed" && c.TaskMask != 14 && c.Condition == "full" &&
                c.Strategy != "original" && c.Passed) ? "PASS" : "FAIL";
        }
        return new(publicPassed ? "PASS" : "FAIL", sealedStatus, generated, cases.ToArray(), baselines.ToArray(), measurements.ToArray());
    }
}
