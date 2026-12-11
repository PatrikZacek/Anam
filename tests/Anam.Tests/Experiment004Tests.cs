using Anam.Engine;
using Anam.Experiments;
namespace Anam.Tests;

/// <summary>Adversarial invariants of the new virtual hardware.</summary>
internal static class Experiment004Tests
{
    public static int RunAll()
    {
        var tests = new (string, Action)[]
        {
            ("004A hardware fixtures", () => Check(new Experiment004ARunner().Run().Passed)),
            ("RAM-built instruction sequence commits for the next activation", StageCommit),
            ("Candidate scratch execution cannot alter live RAM, graph or programs", TrialIsolation),
            ("Candidate branch into operand is rejected atomically", InvalidBranch),
            ("Candidate out-of-range PATCH faults without changing code", BadPatch),
            ("Candidate trial is isolated and charged", TrialBudget),
            ("Recruitment is bounded and cannot overwrite occupied neurons", Recruitment),
            ("Neuron-issued link create, weaken, remove is traced", Links),
            ("Frozen graph suppresses explicit and implicit plasticity", FrozenGraph),
            ("Saved bytecode can be restored without Core", Restore),
            ("Cancellation preserves queued events", Cancel),
            ("Queue and audit memory budgets stop safely", Budgets),
            ("004A execution traces are deterministic", Determinism)
        };
        foreach (var (name, test) in tests)
        {
            try { test(); Console.WriteLine("PASS " + name); }
            catch (Exception ex) { Console.Error.WriteLine("FAIL " + name + ": " + ex); return 1; }
        }
        Console.WriteLine($"All {tests.Length} Experiment 004 tests passed."); return 0;
    }
    private static NeuralMachine Machine(string assembly, SimulationOptions? options = null)
    {
        var m = new NeuralMachine(options ?? Experiment004Limits.Options());
        m.Core.InstallProgram(0, new BytecodeAssembler().Assemble(assembly), true); m.Core.Freeze(); return m;
    }
    private static void Tick(NeuralMachine m, byte value = 1) { m.Environment.Stimulate(0, value); m.RunUntil(m.CurrentTick + 1); }
    private static void Check(bool value) { if (!value) throw new InvalidOperationException("Invariant failed."); }
    private static void StageCommit()
    {
        var payload = new BytecodeAssembler().Assemble("READ R0\nSTR 0 R0\nHALT");
        var source = string.Join("\n", payload.Select((b, i) => $"CONST R0 {b}\nSTR {i} R0")) + $"\nCONST R0 {payload.Length}\nSTAGE R0\nCOMMIT R7";
        var m = Machine(source); Tick(m); Check(payload.SequenceEqual(m.ReadProgram(0))); Tick(m, 77);
        Check(m.ReadMemory(0)[0] == 77 && m.GetStatistics().ProgramWrites == 1);
    }
    private static void TrialIsolation()
    {
        var payload = new BytecodeAssembler().Assemble("CONST R0 99\nSTR 0 R0\nSEND R0\nBEGIN\nRECRUIT R1\nHALT");
        var source = string.Join("\n", payload.Select((b, i) => $"CONST R0 {b}\nSTR {i} R0")) + $"\nCONST R0 {payload.Length}\nSTAGE R0\nTRIAL R0 R1 R2\nSTR 254 R1\nHALT";
        var m = Machine(source); var before = m.ReadProgram(0); Tick(m);
        Check(m.ReadMemory(0)[254] == 99 && m.ReadMemory(0)[0] == payload[0] && before.SequenceEqual(m.ReadProgram(0)) &&
            m.GetStatistics().ProgrammedNeurons == 1 && m.GetStatistics().TransmittedSpikes == 0);
    }
    private static void InvalidBranch()
    {

        // Build an independently known invalid branch payload via RAM, avoiding reliance on instruction offsets.
        var m = Machine("CONST R0 8\nSTR 0 R0\nCONST R0 1\nSTR 1 R0\nCONST R0 0\nSTR 2 R0\nCONST R0 3\nSTAGE R0\nCOMMIT R1");
        var before = m.ReadProgram(0); Tick(m);
        Check(before.SequenceEqual(m.ReadProgram(0)) && m.ReadAudit().Any(e => e.Operation == "commit" && !e.Success));
    }
    private static void BadPatch()
    {
        var m = Machine("BEGIN\nCONST R0 13\nPATCH 65535 R0\nHALT"); var before = m.ReadProgram(0); Tick(m);
        Check(m.GetStatistics().Faults == 1 && before.SequenceEqual(m.ReadProgram(0)));
    }
    private static void TrialBudget()
    {
        var m = Machine("CONST R0 8\nSTR 0 R0\nCONST R0 0\nSTR 1 R0\nSTR 2 R0\nCONST R0 3\nSTAGE R0\nTRIAL R0 R1 R2\nHALT",
            Experiment004Limits.Options() with { InstructionBudget = 32 }); Tick(m);
        Check(m.GetStatistics().ExecutedInstructions == 32 && m.GetStatistics().Faults == 1 && m.GetStatistics().ProgramWrites == 0);
    }
    private static void Recruitment()
    {
        var m = Machine("CONST R0 13\nSTR 0 R0\nCONST R0 1\nSTAGE R0\nRECRUIT R1\nRECRUIT R2\nRECRUIT R3\nSTR 10 R1\nSTR 11 R2\nSTR 12 R3\nHALT",
            Experiment004Limits.Options() with { RecruitmentRadius = 2 }); Tick(m);
        Check(m.ReadMemory(0)[10] == 1 && m.ReadMemory(0)[11] == 2 && m.ReadMemory(0)[12] == 255 && m.GetStatistics().ProgrammedNeurons == 3);
    }
    private static void Links()
    {
        var m = Machine("CONST R0 1\nCONST R1 255\nLINK R0 R1\nCONST R1 128\nLINK R0 R1\nCONST R1 0\nLINK R0 R1\nHALT"); Tick(m);
        Check(m.GetStatistics().ActiveSynapses == 0 && new[] { "link-create", "link-set", "link-remove" }.All(op => m.ReadAudit().Any(e => e.Operation == op && e.Origin == "Neuron")));
    }
    private static void FrozenGraph()
    {
        var m = new NeuralMachine(Experiment004Limits.Options(true) with { DecayPerTick = 0.5f, ForgetAfterTicks = 1 });
        m.Core.InstallProgram(0, new BytecodeAssembler().Assemble("CONST R0 1\nCONST R1 0\nLINK R0 R1\nHALT"));
        m.Core.Connect(0, 1, 1); m.Core.Freeze(); Tick(m); m.RunUntil(100);
        Check(m.GetStatistics().ActiveSynapses == 1 && m.ReadProgram(0).Length > 0);
    }
    private static void Restore()
    {
        var m = Machine("LDR R0 0\nJZ R0 first\nRESTORE R7\nfirst: SAVE\nCONST R0 1\nSTR 0 R0\nBEGIN\nCONST R0 0\nPATCH 22 R0\nCOMMIT R7");
        // Candidate changes the final COMMIT status register, preserving a valid instruction stream.
        var code = m.ReadProgram(0); var commit = code.Length - 2;
        var source = $"LDR R0 0\nJZ R0 first\nRESTORE R7\nfirst: SAVE\nCONST R0 1\nSTR 0 R0\nBEGIN\nCONST R0 0\nPATCH {commit + 1} R0\nCOMMIT R7";
        m = Machine(source); var before = m.ReadProgram(0); Tick(m); Check(!before.SequenceEqual(m.ReadProgram(0))); Tick(m);
        Check(before.SequenceEqual(m.ReadProgram(0)) && m.ReadAudit().Any(e => e.Operation == "restore" && e.Success));
    }
    private static void Cancel()
    {
        var m = Machine("HALT"); m.Environment.Stimulate(0, 1);
        try { m.RunUntil(1, new CancellationToken(true)); throw new Exception("Did not cancel"); } catch (OperationCanceledException) { }
        Check(m.GetStatistics().PendingSpikes == 1 && m.GetStatistics().ExecutedInstructions == 0);
    }
    private static void Budgets()
    {
        var m = Machine("HALT", Experiment004Limits.Options() with { MaximumPendingEvents = 1 }); m.Environment.Stimulate(0, 1);
        try { m.Environment.Stimulate(0, 1); throw new Exception("No queue limit"); } catch (InvalidOperationException) { }
        Check(m.GetStatistics().PendingSpikes == 1);
        m = Machine("HALT", Experiment004Limits.Options() with { MaximumAuditRecords = 2 });
        try { Tick(m); throw new Exception("No audit limit"); } catch (InvalidOperationException) { }
        Check(m.GetStatistics().ExecutedInstructions == 0);
    }
    private static void Determinism()
    {
        var a = new Experiment004ARunner().Run(); var b = new Experiment004ARunner().Run();
        Check(System.Text.Json.JsonSerializer.Serialize(a.Cases) == System.Text.Json.JsonSerializer.Serialize(b.Cases));
    }
}
