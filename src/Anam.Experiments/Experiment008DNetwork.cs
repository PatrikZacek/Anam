using Anam.Engine;

namespace Anam.Experiments;

/// <summary>Opt-in evidence learner; historical programs, ISA, topology and hardware are unchanged.</summary>
public static class Experiment008DNetwork
{
    /// <summary>Constructs an eight-neuron learner with four uniform, initially neutral associations.</summary>
    public static NeuralMachine Create(string condition = "C")
    {
        if (condition is not ("L" or "C" or "D" or "N" or "S")) throw new ArgumentException("Unknown condition.");
        var m = Experiment008ANetwork.Bare();
        foreach (int id in new[] { 0, 1, 2, 6 }) m.Core.InstallProgram(id, Experiment008APrograms.Relay(), true);
        m.Core.InstallProgram(5, Experiment008APrograms.Readout(), true);
        foreach (int owner in new[] { 3, 4 })
        {
            m.Core.InstallProgram(owner, Experiment008DPrograms.Owner(condition), true);
            m.Core.ConfigureLocalPlasticity(new() { Owner = owner, MutableBytes = condition == "D" ? [] : [2, 5],
                OutgoingTargets = [5], CodeEnabled = condition is "L" or "C" or "S", SynapsesEnabled = false });
        }
        foreach (var (source, target) in new[] { (0, 3), (1, 4), (2, 3), (2, 4), (6, 3), (6, 4), (3, 5), (4, 5) })
            m.Core.Connect(source, target, 1);
        m.Core.Freeze();
        return m;
    }

    /// <summary>Read-only signed evidence; untouched RAM initialization is interpreted as neutral.</summary>
    public static int Evidence(NeuralMachine m, string condition, int context, int cue) => condition == "D"
        ? (m.ReadMemory(3 + cue)[6] == 0 ? 0 : m.ReadMemory(3 + cue)[3 + context] - 3)
        : m.ReadProgram(3 + cue)[context == 1 ? 2 : 5] - 3;

    /// <summary>Detached reset preserves retained evidence and bounded local update counters.</summary>
    public static NeuralMachine Clone(NeuralMachine m, string condition) => m.CreateLocalIntervention(clearState: true,
        preservedMemoryAddresses: condition == "D" ? [4, 5, 6, 7] : [7]);

    /// <summary>Physical exposure; prediction precedes outcome, with no evaluator information sent to the VM.</summary>
    public static void Episode(NeuralMachine m, int context, int cue, bool outcome, int phase = 0, int gap = 3, int outcomeGap = 4)
    {
        if (phase is < 0 or > 3 || gap is < 3 or > 7 || outcomeGap is < 4 or > 7) throw new ArgumentOutOfRangeException(nameof(gap));
        long start = m.CurrentTick;
        var events = new List<(long, int, byte)> { (start + 1 + phase, 6, (byte)context), (start + 1 + phase + gap, cue, 3) };
        if (outcome) events.Add((start + 1 + phase + gap + outcomeGap, 2, 1));
        Experiment008CNetwork.Advance(m, start + 40, events.ToArray());
    }
}
