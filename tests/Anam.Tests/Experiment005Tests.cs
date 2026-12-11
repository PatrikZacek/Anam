using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;
namespace Anam.Tests;
/// <summary>Public-only controls, replay determinism, independent permissions and sealed-design checks.</summary>
internal static class Experiment005Tests
{
    public static int RunAll()
    {
        try
        {
            var a = new Experiment005Runner().Run(publicOnly: true);
            Check(a.Status == "completed", a.Failure ?? "public phase failed");
            var full = a.Cases.Single(c => c.Condition == "full");
            Check(full.Converged && full.EvaluationCorrect == 100, "distributed public function");
            Check(full.Final.Statistics.Faults == 0, "zero VM faults");
            Check(a.Cases.Where(c => c.Condition.StartsWith("ablate-")).All(c => !c.Converged), "all computation ablations impair");
            Check(a.Cases.Where(c => c.Condition is "no-structure" or "no-feedback" or "teacher-only").All(c => !c.Converged), "controls fail");
            Check(full.Episodes.SelectMany(e => e.Trace).Any(e => e.Operation == "recruit" && e.Origin == "Neuron" && e.Success), "VM recruitment provenance");
            Check(full.Episodes.SelectMany(e => e.Trace).Count(e => e.Operation == "link-create" && e.Success) == 2, "VM link provenance");
            Check(!full.ChangedDuringEvaluation, "evaluation cannot train");
            var b = new Experiment005Runner().Run(publicOnly: true);
            Check(JsonSerializer.Serialize(a.Cases) == JsonSerializer.Serialize(b.Cases), "deterministic public replay");
            Check(!Experiment005Problem.Training().Intersect(Experiment005Problem.Evaluation()).Any(), "disjoint inputs");
            foreach (var threshold in new byte[] {32,64,96,128})
                Check(Experiment005Problem.Evaluation().Any(p => p.X == threshold - 1) && Experiment005Problem.Evaluation().Any(p => p.X == threshold + 1), "boundary coverage");
            using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
            Check(new Experiment005Runner().Run(publicOnly: true, token: cancelled.Token).Status == "incomplete", "cancelled partial report");
            Permission();
            var learning = new Experiment005Runner().ValidateLearning();
            Check(learning.Where(c => c.Problem.Family == "sum").All(c => c.Converged && c.EvaluationCorrect == c.EvaluationTotal && !c.ChangedDuringEvaluation), "005B public adaptation and discriminating generalization");
            Check(learning.Where(c => c.Problem.Family == "xor").All(c => !c.Converged), "005C new-family failure is preserved");
            Check(learning.Single(c => c.Condition == "retained" && c.Problem.Index == 1).ReusedStructure, "005C records retained topology");
            Check(learning.All(c => c.Initial.CoreFrozen && c.Final.CoreFrozen && c.Final.Statistics.Faults == 0), "005B/C freeze and fault invariants");
            Check(learning.SelectMany(c => c.Episodes).SelectMany(e => e.Trace).All(e => e.Origin != "Core"), "005B/C no post-freeze host programming");
            // XOR is representable by the current ISA, but deliberately absent from the search grammar.
            var xor = new BytecodeAssembler().Assemble("READ R0\nCONST R1 3\nGT R2 R0 R1\nGT R3 R1 R0\nADD R2 R3\nCONST R0 3\nSUB R0 R2\nSTR 0 R0\nHALT");
            new BytecodeVerifier().Verify(xor);
            var representable = new NeuralMachine(); representable.Core.InstallProgram(0, xor, true); representable.Core.Freeze();
            foreach (var value in new byte[] {2,3,4})
            {
                representable.Environment.Stimulate(0, value); representable.RunUntil(representable.CurrentTick + 1);
                Check(representable.ReadMemory(0)[0] == (value == 3 ? 3 : 2), "XOR composition is executable in existing ISA");
            }
            Console.WriteLine("PASS Experiment 005: public distributed construction, controls, causal ablations, determinism, boundaries, cancellation, permission separation and ISA representability");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("FAIL Experiment 005: " + ex); return 1; }
    }

    private static void Permission()
    {
        var m = new NeuralMachine(Experiment004Limits.Options() with { SelfModificationEnabled = false });
        var code = new BytecodeAssembler().Assemble("BEGIN\nCONST R0 0\nPATCH 0 R0\nCOMMIT R7");
        m.Core.InstallProgram(0, code, true); m.Core.Freeze(); m.Environment.Stimulate(0, 1); m.RunUntil(1);
        Check(m.ReadProgram(0).SequenceEqual(code), "no-self-modification blocks generalized commit");
        Check(m.ReadAudit().Any(e => e.Operation == "commit" && !e.Success), "denied commit audited");
    }

    private static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
}