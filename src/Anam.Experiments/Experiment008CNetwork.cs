using Anam.Engine;

namespace Anam.Experiments;

/// <summary>Eight-neuron integration using the unchanged 008-B virtual hardware.</summary>
public static class Experiment008CNetwork
{
    /// <summary>Installs only generic interfaces and a uniform rule, then irreversibly freezes Core.</summary>
    public static NeuralMachine Create(string condition = "SC")
    {
        if (!new[] { "S0", "SC", "SSC", "DATA" }.Contains(condition)) throw new ArgumentException("Unknown representation.");
        var m = Experiment008ANetwork.Bare();
        foreach (int id in new[] { 0, 1, 2, 6 }) m.Core.InstallProgram(id, Experiment008APrograms.Relay(), true);
        m.Core.InstallProgram(5, Experiment008APrograms.Readout(), true);
        foreach (int owner in new[] { 3, 4 })
        {
            m.Core.InstallProgram(owner, Experiment008CPrograms.Owner(condition == "DATA"), true);
            m.Core.ConfigureLocalPlasticity(new() { Owner = owner, MutableBytes = condition == "DATA" ? [] : [2, 5],
                OutgoingTargets = [5], CodeEnabled = condition is "SC" or "SSC", SynapsesEnabled = condition == "SSC" });
        }
        foreach (var (source, target) in new[] { (0, 3), (1, 4), (2, 3), (2, 4), (6, 3), (6, 4), (3, 5), (4, 5) })
            m.Core.Connect(source, target, 1);
        m.Core.Freeze();
        return m;
    }

    /// <summary>Delivers actual sensory events and a target-independent clock; never edits learner state.</summary>
    public static void Advance(NeuralMachine m, long end, params (long Tick, int Port, byte Value)[] events)
    {
        for (long tick = m.CurrentTick + 1; tick <= end; tick++)
        {
            foreach (var e in events.Where(e => e.Tick == tick)) Experiment008ANetwork.Input(m, e.Port, e.Value, tick);
            if (tick % 4 == 0) foreach (int owner in new[] { 3, 4 }) Experiment008ANetwork.Input(m, owner, 0, tick);
            m.RunUntil(tick);
        }
        if (m.GetStatistics().PendingSpikes != 0) throw new InvalidOperationException("Non-quiescent boundary.");
    }

    /// <summary>Engineering exposure only; the outcome is an event, and omission supplies no correctness bit.</summary>
    public static void Episode(NeuralMachine m, int context, int cue, bool outcome, int gap = 3, int outcomeGap = 4)
    {
        long start = m.CurrentTick;
        var events = new List<(long, int, byte)>();
        if (context >= 0) events.Add((start + 1, 6, (byte)context));
        if (cue >= 0) events.Add((start + 1 + gap, cue, 3));
        if (outcome) events.Add((start + 1 + gap + outcomeGap, 2, 1));
        Advance(m, start + 40, events.ToArray());
    }

    /// <summary>Clears fast state on a detached clone, preserving only declared DATA parameters.</summary>
    public static NeuralMachine ProbeClone(NeuralMachine m, string condition) =>
        m.CreateLocalIntervention(clearState: true, preservedMemoryAddresses: condition == "DATA" ? [4, 5] : []);

    /// <summary>Reports actual responses including late or ambiguous activity, without feeding assessment back.</summary>
    public static string Probe(NeuralMachine m, int context, int cue, string condition = "SC", int gap = 3, int outcomeGap = 4, Experiment008BWork? work = null)
    {
        var clone = ProbeClone(m, condition);
        long start = clone.CurrentTick, cueTick = start + 1 + gap;
        int offset = clone.ReadAudit().Count;
        var before = clone.GetStatistics();
        Episode(clone, context, cue, false, gap, outcomeGap);
        work?.Add(before, clone.GetStatistics(), clone.ReadAudit().Count - offset + 1);
        var outputs = clone.ReadAudit().Skip(offset).Where(a => a.Operation == "activation" && a.Actor == 5 && a.Success).ToArray();
        if (outputs.Length == 0) return "none";
        if (cue < 0 || outputs.Length != 1 || outputs[0].Tick <= cueTick) return "invalid";
        return outputs[0].Tick < cueTick + outcomeGap ? "positive" : "late";
    }
}
