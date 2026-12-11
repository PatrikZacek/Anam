using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Environment-only held-out scoring and analysis replicas; no search decisions are made here.</summary>
public static class Experiment006DEvaluation
{
    /// <summary>Collects every actual held-out output without rewards.</summary>
    public static Experiment006DHeldOutRow[] Run(NeuralMachine m, byte mask, CancellationToken token)
    {
        var rows = new List<Experiment006DHeldOutRow>(); ushort epoch = 1000;
        foreach (var (x, y) in Experiment006Task.EvaluationPairs)
        {
            token.ThrowIfCancellationRequested();
            var end = m.CurrentTick + 8;
            if (!m.Environment.ScheduleV2(0, x, epoch, m.CurrentTick + 1, end) ||
                !m.Environment.ScheduleV2(2, y, epoch, m.CurrentTick + 1, end)) throw new InvalidOperationException("Held-out input rejected.");
            m.RunUntil(end, token); var ram = m.ReadMemory(1);
            var ready = ram[1] == 1 && (ram[2] | ram[3] << 8) == epoch;
            var expected = Experiment006Task.Expected(mask, x, y);
            rows.Add(new(x, y, expected, ram[0], ready, ready && ram[0] == expected)); epoch++;
        }
        return rows.ToArray();
    }

    /// <summary>Independent frozen evaluation/ablation replica; not returned to any learning experiment.</summary>
    public static NeuralMachine Replica(byte[] receiver, IEnumerable<SynapseStateSnapshot>? links = null)
    {
        var m = new NeuralMachine(Experiment006CircuitFixture.Options);
        var sensor = new BytecodeAssembler().Assemble(Experiment006SynthesisScaffold.Sensor);
        m.Core.InstallProgram(0, sensor, true, "006D analysis-only replica");
        m.Core.InstallProgram(2, sensor, true, "006D analysis-only replica");
        m.Core.InstallProgram(1, receiver, true, "006D analysis-only replica; not learner assistance");
        foreach (var link in links ?? new[] { new SynapseStateSnapshot(0, 1, 1, 0), new SynapseStateSnapshot(2, 1, 1, 0) })
            m.Core.Connect(link.Source, link.Target, link.StoredStrength);
        m.Core.Freeze(); return m;
    }

    /// <summary>Behavior signature ignores labels and score; readiness is part of observable behavior.</summary>
    public static string Behavior(CircuitAttempt attempt) => string.Join(",",
        attempt.Evaluations.Where((_, index) => index % 2 == 0).Select(e => e.Ready ? e.Output.ToString(System.Globalization.CultureInfo.InvariantCulture) : "missing"));
}
