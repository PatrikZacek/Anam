using System.Security.Cryptography;
using System.Text.Json;
using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Preregistered bounded search experiment; host schedules inputs but never selects learner instructions.</summary>
public sealed class Experiment006SynthesisRunner
{
    private static readonly string[] Conditions = ["full", "no-code", "no-structure", "no-feedback", "teacher-only"];

    /// <summary>Builds all code before freeze. Caller may supply only training inputs/feedback afterward.</summary>
    public static NeuralMachine Initialize(int seed, string condition)
    {
        var options = Experiment006CircuitFixture.Options with {
            SelfModificationEnabled = condition != "no-code", StructuralPlasticityEnabled = condition != "no-structure"
        };
        var machine = Experiment006CircuitFixture.Create(Experiment006SynthesisScaffold.Learner(seed),
            new CircuitTrialLimits { FeedbackEnabled = condition != "no-feedback" }, options,
            "Development-authored generic VM constructor/mutator; no target-specific combination or solution table");
        var assembler = new BytecodeAssembler();
        machine.Core.InstallProgram(0, assembler.Assemble(Experiment006SynthesisScaffold.Sensor), true, "Generic predicate sensor, not Boolean target composition");
        machine.Core.InstallProgram(2, assembler.Assemble(Experiment006SynthesisScaffold.Sensor), true, "Generic predicate sensor, not Boolean target composition");
        machine.Core.Freeze();
        return machine;
    }

    /// <summary>Runs public controls first; sealed identities are generated only after the preregistered gate.</summary>
    public Experiment006SynthesisReport Run(int seed = 6006, CancellationToken token = default)
    {
        var cases = new List<Experiment006SynthesisCase>(); var baselines = new List<Experiment006BaselineResult>();
        for (var offset = 0; offset < 3; offset++)
        {
            var current = seed + offset;
            foreach (var condition in Conditions) cases.Add(RunCase(Initialize(current, condition), "public", condition, current, 14, token));
            baselines.Add(new Experiment006SearchBaseline().Run("public", current, 14, token));
        }
        var gate = cases.Any(c => c.Condition == "full" && c.ExecutableStructures >= 2 && c.NewComposition &&
            c.EvaluationCorrect == c.EvaluationTotal && c.CodeAblationCorrect < c.EvaluationCorrect && !c.EvaluationChangedCodeOrTopology);
        var generated = 0;
        if (gate)
        {
            for (var offset = 0; offset < 3; offset++)
            {
                var current = seed + 100 + offset;
                // Freeze every condition before generating this target identity. No teacher object exists here.
                var machines = Conditions.Select(c => (Condition: c, Machine: Initialize(current, c))).ToArray();
                if (machines.Any(m => !m.Machine.Core.IsFrozen)) throw new InvalidOperationException("Core not frozen.");
                byte[] masks = [8, 14, 6, 9];
                var mask = masks[new Random(current ^ 0x6006).Next(masks.Length)]; generated++;
                foreach (var item in machines) cases.Add(RunCase(item.Machine, "sealed", item.Condition, current, mask, token));
                baselines.Add(new Experiment006SearchBaseline().Run("sealed", current, mask, token));
            }
        }
        var pass = cases.Any(c => c.Phase == "sealed" && c.Condition == "full" && c.NewComposition && c.ExecutableStructures >= 2 &&
            c.EvaluationCorrect == c.EvaluationTotal && c.CodeAblationCorrect < c.EvaluationCorrect && !c.EvaluationChangedCodeOrTopology);
        return new(pass ? "PASS" : "FAIL", gate, generated,
            pass ? "Narrow search-based synthesis within a supplied vocabulary; not invented search rules, meta-learning or strict distributed necessity." :
            gate ? "Sealed criterion failed under preregistered vocabulary/budget; no repair performed." :
            "Public synthesis gate failed; sealed targets were not generated. Candidate construction/evaluation ran, but useful synthesis under this grammar and budget was not established.",
            cases.ToArray(), baselines.ToArray());
    }

    private static Experiment006SynthesisCase RunCase(NeuralMachine m, string phase, string condition, int seed, byte mask, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var initial = m.CaptureProtocolSnapshot();
        var library = initial.Machine.Neurons.Select(n => n.Program).Append(Convert.ToHexString(Experiment006SynthesisScaffold.Frame())).ToArray();
        var libraryHash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(library)));
        m.Environment.SetCircuitTraining(Experiment006Task.Training(mask));
        if (condition != "teacher-only")
            for (ushort epoch = 1; epoch <= 64; epoch++)
            {
                token.ThrowIfCancellationRequested();
                Experiment006CircuitFixture.Activate(m, 0, epoch, token: token);
                if (m.ReadMemory(3)[221] == 4) break; // neuron already halts when it has a perfect training score
            }
        var code = m.ReadProgram(1); var graph = JsonSerializer.Serialize(m.CaptureSnapshot().Synapses);
        var evaluated = Experiment006Task.Evaluate(m, mask, token);
        var changed = !code.SequenceEqual(m.ReadProgram(1)) || graph != JsonSerializer.Serialize(m.CaptureSnapshot().Synapses);
        var attempts = m.ReadCircuitAudit().ToArray();
        var structures = attempts.Where(a => a.ExecutionValid).Select(a => Experiment006SynthesisScaffold.Structure(Convert.FromHexString(a.CandidateHex))).Distinct().Count();
        var newComposition = code.Length == Experiment006SynthesisScaffold.Frame().Length &&
            Experiment006SynthesisScaffold.Structure(code) != Experiment006SynthesisScaffold.Structure(Experiment006SynthesisScaffold.Frame()) &&
            !library.Contains(Convert.ToHexString(code));
        var ablation = condition == "full" ? EvaluateAblation(m, mask, token) : -1;
        return new(phase, condition, seed, mask, attempts.Length, structures, evaluated, 16, newComposition, ablation, changed,
            libraryHash, Convert.ToHexString(SHA256.HashData(code)), initial, m.CaptureProtocolSnapshot(), attempts, m.ReadAudit().ToArray());
    }

    private static int EvaluateAblation(NeuralMachine original, byte mask, CancellationToken token)
    {
        // Independent analysis-only replica, frozen before evaluation; cannot repair or feed bytes to the learner.
        var clone = new NeuralMachine(Experiment006CircuitFixture.Options);
        clone.Core.InstallProgram(0, original.ReadProgram(0), true, "Read-only ablation replica");
        clone.Core.InstallProgram(2, original.ReadProgram(2), true, "Read-only ablation replica");
        clone.Core.InstallProgram(1, Experiment006SynthesisScaffold.Frame(), true, "Code ablation: neutral computation cells");
        foreach (var s in original.CaptureSnapshot().Synapses) clone.Core.Connect(s.Source, s.Target, s.StoredStrength);
        clone.Core.Freeze();
        return Experiment006Task.Evaluate(clone, mask, token);
    }
}
