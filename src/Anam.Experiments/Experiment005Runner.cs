using System.Diagnostics;
using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Bounded environment, scoring, controls and transfer comparisons; no host learner edits VM state.</summary>
public sealed class Experiment005Runner
{
    /// <summary>Runs public A followed by sealed B/C only after the public scaffold has passed.</summary>
    public Experiment005Report Run(int seed = 5005, bool publicOnly = false, CancellationToken token = default, Experiment005Scaffold? acceptedScaffold = null, int teacherInteractions = 0)
    {
        if (seed <= 0 || seed > int.MaxValue - 2) throw new ArgumentOutOfRangeException(nameof(seed));
        using var process = Process.GetCurrentProcess();
        var cpu = process.TotalProcessorTime;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(60));
        var scaffold = acceptedScaffold ?? new Experiment005Scaffold();
        var cases = new List<Experiment005Case>();
        var seeds = new[] { seed, seed + 1, seed + 2 };
        string? failure = null;
        try
        {
            var problem = new Experiment005Problem(0, 0, "sum", 32, 32);
            foreach (var condition in new[] { "full", "no-self-modification", "no-structure", "no-feedback", "teacher-only", "ablate-left", "ablate-right", "ablate-combiner" })
                cases.Add(Evaluate("A", condition, problem, Create(scaffold, condition), false, deadline.Token));
            var a = cases.Single(c => c.Phase == "A" && c.Condition == "full");
            if (!a.Converged || a.EvaluationCorrect != a.EvaluationTotal)
                failure = "005A failed: B/C gated; no scaffold repair after sealed results.";
            else if (!publicOnly)
            {
                // All accepted code has been compiled and all Core instances freeze before task exposure.
                // Independent PRNG streams define tasks; no model/provider exists in this runner.
                foreach (var s in seeds)
                {
                    var retained = Create(scaffold, "full");
                    var random = new Random(s);
                    var tasks = Enumerable.Range(0, 3).Select(i => new Experiment005Problem(s, i, "sum",
                        (byte)(32 * random.Next(1, 5)), (byte)(32 * random.Next(1, 5)))).ToArray();
                    foreach (var task in tasks)
                    {
                        foreach (var condition in new[] { "full", "no-self-modification", "no-structure", "no-feedback", "teacher-only" })
                            cases.Add(Evaluate("B", condition, task, Create(scaffold, condition), false, deadline.Token));
                        cases.Add(Evaluate("C", "retained", task, retained, retained.GetStatistics().ActiveSynapses == 2, deadline.Token));
                    }
                    // New representable family outside the scaffold's search grammar; do not repair it.
                    var transfer = new Experiment005Problem(s, 3, "xor", (byte)(32 * random.Next(1, 5)), (byte)(32 * random.Next(1, 5)));
                    cases.Add(Evaluate("C", "fresh-new-family", transfer, Create(scaffold, "full"), false, deadline.Token));
                    cases.Add(Evaluate("C", "retained-new-family", transfer, retained, true, deadline.Token));
                }
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or InvalidOperationException)
        { failure = ex.Message; }
        process.Refresh();
        var fullA = cases.FirstOrDefault(c => c.Phase == "A" && c.Condition == "full");
        var distributed = fullA is { Converged: true } && cases.Where(c => c.Condition.StartsWith("ablate-")).Count(c => !c.Converged) == 3;
        var adapted = cases.Where(c => c.Phase == "B" && c.Condition == "full").ToArray();
        var trace = cases.SelectMany(c => c.Episodes).SelectMany(e => e.Trace).ToArray();
        return new("005-v1", failure == null ? "completed" : "incomplete", failure, scaffold.Sha256, scaffold.Origin,
            Convert.ToHexString(scaffold.Left), Convert.ToHexString(scaffold.Right), teacherInteractions, seeds,
            (process.TotalProcessorTime - cpu).TotalMilliseconds, process.PeakWorkingSet64,
            new Dictionary<string, string>
            {
                ["Distributed computation"] = distributed ? "PASS: separate sensor computations and combiner are causally necessary in this topology; single-sensor access constraint only" : "FAIL: causal evidence incomplete",
                ["Autonomous program synthesis"] = trace.Any(e => e.Operation == "recruit" && e.Success) ? "PASS (narrow): VM constructs and installs a functional template; novel algorithm synthesis NOT demonstrated" : "FAIL",
                ["Structural adaptation"] = trace.Any(e => e.Operation == "link-create" && e.Success) ? "PASS: feedback-triggered VM recruitment and links" : "FAIL",
                ["Task adaptation"] = adapted.Length > 0 && adapted.All(c => c.Converged) ? "PASS within finite preauthored grammar" : "FAIL / not established",
                ["Generalization"] = adapted.Length > 0 && adapted.All(c => c.EvaluationCorrect == c.EvaluationTotal && !c.ChangedDuringEvaluation) ? "PASS on disjoint discriminating odd inputs" : "FAIL / not established",
                ["Learning transfer"] = "FAIL: retained constants/counter phase/topology do not establish strategy transfer; compare raw costs",
                ["Meta-learning"] = "FAIL: search mechanism is fixed teacher-authored enumeration",
                ["Strict resource lower bound"] = "FAIL: sensor locality prevents one isolated neuron seeing both inputs, but a forwarding/fused alternative is not excluded by a proven memory/instruction bound",
                ["CLI teacher protocol"] = acceptedScaffold == null ? "NOT USED: disclosed preauthored development fixture" : "PASS: validated immutable lesson through existing CLI transport or offline replay; algorithm provenance remains preauthored"
            }, cases);
    }

    /// <summary>Public development fixtures for B/C tests; never uses sealed task seeds.</summary>
    public IReadOnlyList<Experiment005Case> ValidateLearning(CancellationToken token = default)
    {
        var scaffold = new Experiment005Scaffold();
        var retained = Create(scaffold, "full");
        var cases = new List<Experiment005Case>();
        foreach (var task in new[] { new Experiment005Problem(0, 0, "sum", 64, 96), new Experiment005Problem(0, 1, "sum", 32, 64) })
        {
            cases.Add(Evaluate("B-public", "full", task, Create(scaffold, "full"), false, token));
            cases.Add(Evaluate("C-public", "retained", task, retained, retained.GetStatistics().ActiveSynapses == 2, token));
        }
        var novel = new Experiment005Problem(0, 2, "xor", 64, 96);
        cases.Add(Evaluate("C-public", "fresh-new-family", novel, Create(scaffold, "full"), false, token));
        cases.Add(Evaluate("C-public", "retained-new-family", novel, retained, true, token));
        return cases;
    }

    private static NeuralMachine Create(Experiment005Scaffold scaffold, string condition)
    {
        var machine = new NeuralMachine(Experiment004Limits.Options() with
        {
            SelfModificationEnabled = condition is not ("no-self-modification" or "teacher-only"),
            StructuralPlasticityEnabled = condition is not ("no-structure" or "teacher-only"),
            MaximumAuditRecords = 150000
        });
        // Ablation is a preregistered initial intervention, never a post-freeze host repair.
        var left = (byte[])scaffold.Left.Clone(); var right = (byte[])scaffold.Right.Clone();
        if (condition is "ablate-left" or "ablate-right")
        {
            var code = condition == "ablate-left" ? left : right;
            // Exact byte pattern: GT R0 R0 R1 -> CONST R0 0; NOP. Preserve offsets and communication.
            var matches = Enumerable.Range(0, code.Length - 3).Where(i => code[i] == (byte)OpCode.GreaterThan && code[i+1] == 0 && code[i+2] == 0 && code[i+3] == 1).ToArray();
            if (matches.Length != 1) throw new InvalidOperationException("Ambiguous computational ablation.");
            var offset = matches[0]; code[offset] = (byte)OpCode.LoadImmediate; code[offset+2] = 0; code[offset+3] = 0;
        }
        machine.Core.InstallProgram(0, left, true, scaffold.Origin);
        machine.Core.InstallProgram(2, right, true, scaffold.Origin);
        if (condition == "ablate-combiner") machine.Core.InstallProgram(1, new BytecodeAssembler().Assemble("HALT"), true, "Preregistered occupied inert combiner intervention");
        machine.Core.Freeze();
        return machine;
    }

    private static Experiment005Case Evaluate(string phase, string condition, Experiment005Problem problem,
        NeuralMachine machine, bool reused, CancellationToken token)
    {
        var initial = machine.CaptureSnapshot();
        var episodes = new List<Experiment005Episode>();
        var converged = false;
        using var process = Process.GetCurrentProcess(); var startCpu = process.TotalProcessorTime;
        for (var episode = 1; episode <= 18; episode++)
        {
            token.ThrowIfCancellationRequested(); process.Refresh();
            if (process.WorkingSet64 > 512L * 1024 * 1024 || (process.TotalProcessorTime - startCpu).TotalSeconds > 5)
                throw new InvalidOperationException("005 task CPU/RAM limit exceeded");
            var before = machine.ReadAudit().Count; var instructions = machine.GetStatistics().ExecutedInstructions;
            var training = Experiment005Problem.Training(); var correct = Score(training, null);
            converged = correct == training.Length;
            bool? reward = condition is "no-feedback" or "teacher-only" ? null : converged;
            if (reward.HasValue)
            {
                machine.Environment.DeliverFeedback(0, reward.Value);
                machine.Environment.DeliverFeedback(2, reward.Value);
                machine.RunUntil(machine.CurrentTick + 2, token);
            }
            episodes.Add(new(episode, correct, training.Length, reward, machine.GetStatistics().ExecutedInstructions - instructions,
                machine.ActivatedNeurons, machine.GetStatistics().ProgrammedNeurons, machine.ReadAudit().Skip(before).ToArray()));
            if (converged) break;
        }
        var evaluationStart = machine.ReadAudit().Count;
        var evaluation = Experiment005Problem.Evaluation(); var outputs = new List<byte>();
        var evaluationCorrect = Score(evaluation, outputs);
        var evaluationTrace = machine.ReadAudit().Skip(evaluationStart).ToArray();
        var changed = evaluationTrace.Any(e => e.Origin == "Neuron" && e.Operation is "poke" or "commit" or "recruit" or "link-create" or "link-remove" or "link-set");
        var baseline = 0;
        foreach (var y in new byte[] {32,64,96,128})
        {
            foreach (var x in new byte[] {32,64,96,128})
            {
                baseline++;
                if (Experiment005Problem.Training().All(p => 2 + (p.X > x ? 1 : 0) + (p.Y > y ? 1 : 0) == problem.Expected(p.X, p.Y))) goto Found;
            }
        }
        Found:
        return new(phase, condition, problem, converged, evaluationCorrect, evaluation.Length, outputs.ToArray(), changed,
            baseline, reused, initial, machine.CaptureSnapshot(), episodes, evaluationTrace);

        int Score((byte X, byte Y)[] pairs, List<byte>? output)
        {
            var correct = 0;
            foreach (var pair in pairs)
            {
                token.ThrowIfCancellationRequested();
                machine.Environment.Stimulate(0, pair.X); machine.RunUntil(machine.CurrentTick + 2, token);
                machine.Environment.Stimulate(2, pair.Y); machine.RunUntil(machine.CurrentTick + 2, token);
                var value = machine.ReadMemory(1)[0]; output?.Add(value);
                if (value == problem.Expected(pair.X, pair.Y)) correct++;
            }
            return correct;
        }
    }
}