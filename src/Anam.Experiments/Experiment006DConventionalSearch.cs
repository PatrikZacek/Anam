using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Isolated C# search controller. Its programs/results are never inputs to a neuron learner.</summary>
public sealed class Experiment006DConventionalSearch
{
    /// <summary>Uses the same systematic order and real isolated-circuit evaluation costs as the VM policy.</summary>
    public Experiment006DBaselineTrace Run(string phase, int seed, byte mask, CancellationToken token)
    {
        var trials = new List<Experiment006DBaselineTrial>(); byte[]? bestCode = null; var best = 0; var prefixBest = 0;
        for (var i = 0; i < 256; i++)
        {
            token.ThrowIfCancellationRequested();
            var code = Experiment006DGrammar.Program(Experiment006DTraversalBaseline.Tokens(seed, i));
            var m = Experiment006CircuitFixture.Create(Experiment006CircuitFixture.Author(code),
                authorOrigin: "006D read-only C# baseline proposal transcription; not a learning experiment");
            var sensor = new BytecodeAssembler().Assemble(Experiment006SynthesisScaffold.Sensor);
            m.Core.InstallProgram(0, sensor, true, "Baseline generic sensor");
            m.Core.InstallProgram(2, sensor, true, "Baseline generic sensor"); m.Core.Freeze();
            m.Environment.SetCircuitTraining(Experiment006Task.Training(mask));
            Experiment006CircuitFixture.Activate(m, 0, 1, token: token);
            var a = m.ReadCircuitAudit().Single(); trials.Add(new(i + 1, a));
            if (a.ExecutionValid && a.TrainingScore > best) { best = a.TrainingScore; bestCode = code; }
            if (i < 64) prefixBest = best;
            if (best == 4) break;
        }
        var heldOut = bestCode == null ? [] : Experiment006DEvaluation.Run(Experiment006DEvaluation.Replica(bestCode), mask, token);
        var attempts = trials.Select(t => t.Trial).ToArray();
        return new(new(phase, seed, mask, trials.Count, attempts.Select(a => a.CandidateSha256).Distinct().Count(),
            attempts.Count(a => a.ExecutionValid), attempts.Where(a => a.ExecutionValid).Select(Experiment006DEvaluation.Behavior).Distinct().Count(),
            best, heldOut.Count(r => r.Correct), 16, attempts.Sum(a => a.Instructions), attempts.Sum(a => a.Events),
            Math.Min(64, trials.Count), prefixBest), trials.ToArray(), heldOut);
    }
}
