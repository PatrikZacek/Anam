using Anam.Engine;

namespace Anam.Experiments;

/// <summary>Versioned opt-in admission profile; all historical defaults and neuron programs remain unchanged.</summary>
public static class Experiment008D2Profile
{
    /// <summary>Conservative enforced activation ceiling, independently certified by acyclic control-flow inspection.</summary>
    public const int ActivationInstructions = 512;
    /// <summary>Existing per-machine evidence capacity.</summary>
    public const int AuditCapacity = 160000;
    /// <summary>Whole-case evidence including every detached diagnostic.</summary>
    public const int AggregateCapacity = 320000;
    /// <summary>Profile identity distinct from historical D200K.</summary>
    public const string Name = "008D2-I512-A160K-G320K";
    /// <summary>Constructs unchanged D1 bytecode, ownership and graph with explicitly selected admission limits.</summary>
    public static NeuralMachine Create(string condition, int instructionBudget = ActivationInstructions, int auditCapacity = AuditCapacity)
    {
        if (condition is not ("C" or "D" or "L" or "N" or "S")) throw new ArgumentException("Condition");
        var options = Experiment008ANetwork.Bare().Options with { InstructionBudget = instructionBudget, MaximumAuditRecords = auditCapacity, DiagnosticAuditProfileVersion = 2 };
        var m = new NeuralMachine(options);
        foreach (int id in new[] { 0, 1, 2, 6 }) m.Core.InstallProgram(id, Experiment008APrograms.Relay(), true);
        m.Core.InstallProgram(5, Experiment008APrograms.Readout(), true);
        foreach (int owner in new[] { 3, 4 })
        {
            m.Core.InstallProgram(owner, Experiment008DPrograms.Owner(condition), true);
            m.Core.ConfigureLocalPlasticity(new() { Owner = owner, MutableBytes = condition == "D" ? [] : [2, 5], OutgoingTargets = [5], CodeEnabled = condition is "C" or "L" or "S", SynapsesEnabled = false });
        }
        foreach (var (source, target) in new[] { (0, 3), (1, 4), (2, 3), (2, 4), (6, 3), (6, 4), (3, 5), (4, 5) }) m.Core.Connect(source, target, 1);
        m.Core.Freeze();
        return m;
    }
    /// <summary>Safe diagnostic end after four eligibility clocks and all bounded relay/output delivery.</summary>
    public static long ProbeEnd(long contextTick, long cueTick) => Math.Max(4 * ((contextTick + 1) / 4 + 4), Math.Max(4 * ((cueTick + 1) / 4 + 4), cueTick + 3));
}

