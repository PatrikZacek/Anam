using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;
namespace Anam.Tests;

/// <summary>Distributed-trial isolation, negative cases, resource accounting and atomic publication tests.</summary>
internal static class Experiment006CircuitTests
{
    private static byte[] ValidCode => new BytecodeAssembler().Assemble(Experiment006Fixture.Receiver);
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static string State(NeuralMachine m) => JsonSerializer.Serialize(m.CaptureCircuitState(0, 1, 2));
    private static NeuralMachine Build(byte[]? code = null, CircuitTrialLimits? limits = null)
    {
        var m = Experiment006CircuitFixture.Create(Experiment006CircuitFixture.Author(code ?? ValidCode), limits);
        m.Core.Freeze(); m.Environment.SetCircuitTraining(Experiment006CircuitFixture.Training()); return m;
    }
    private static void Act(NeuralMachine m, byte cmd = 0, ushort epoch = 1, int author = 3)
        => Experiment006CircuitFixture.Activate(m, cmd, epoch, author);

    public static int RunAll()
    {
        try
        {
            var cases = new Experiment006BRunner().Run();
            Check(cases.All(c => c.Passed), "invalid/valid public VM proposals");
            Check(JsonSerializer.Serialize(cases) == JsonSerializer.Serialize(new Experiment006BRunner().Run()), "complete deterministic circuit replay");
            InvalidPrograms(); StaleAndConflicts(); Budgets(); IsolationAndReplay(); Boundaries(); Permissions(); AdditionalCapsAndGraphOnly(); EntireLiveMemoryIsolation();
            Console.WriteLine("PASS Experiment 006B: VM proposals, atomic code+links, stale/conflicting commits, isolation, replay divergence guard, malformed code, nested trials, permissions and all resource caps");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("FAIL Experiment 006B: " + ex); return 1; }
    }

    private static void InvalidPrograms()
    {
        foreach (var code in new byte[][] { [(byte)OpCode.LoadImmediate, 0], [(byte)OpCode.Jump, 1, 0], [255] })
        {
            var m = Build(code); var before = State(m); Act(m); Act(m, 1, 2);
            Check(before == State(m) && !m.ReadCircuitAudit().Single().Committed, "invalid bytecode cannot mutate live circuit");
        }
        foreach (var source in new[] { "CTRIAL R0 R1\nHALT", "TRIAL R0 R1 R2\nHALT", "CBEGIN R0 R1 R2\nHALT" })
        {
            var m = Build(new BytecodeAssembler().Assemble(source)); Act(m); Act(m, 1, 2);
            Check(!m.ReadCircuitAudit().Single().ExecutionValid && !m.ReadCircuitAudit().Single().Committed, "all nested trial protocols forbidden");
        }
    }

    private static void StaleAndConflicts()
    {
        var m = Build(); Act(m);
        m.Environment.ScheduleV2(0, 9, 1, m.CurrentTick + 1, m.CurrentTick + 3);
        m.RunUntil(m.CurrentTick + 1); var before = State(m); Act(m, 1, 2);
        Check(before == State(m) && m.ReadCircuitAudit().Single().Status.Contains("conflict"), "changed member rejects stale commit");

        m = Build(); Act(m);
        m.Environment.SetCircuitTraining(Experiment006CircuitFixture.Training()); Act(m, 1, 2);
        Check(!m.ReadCircuitAudit().Single().Committed && m.ReadCircuitAudit().Single().Status.Contains("Training"), "reward-version conflict");

        var author = Experiment006CircuitFixture.Author(ValidCode);
        m = Experiment006CircuitFixture.Create(author);
        m.Core.InstallProgram(4, new BytecodeAssembler().Assemble(author, 4096), true, "Second VM author for conflict test");
        m.Core.Freeze(); m.Environment.SetCircuitTraining(Experiment006CircuitFixture.Training());
        Act(m); Act(m, 0, 1, 4); Act(m, 1, 2); var accepted = State(m); Act(m, 1, 2, 4);
        Check(m.ReadCircuitAudit().Count(a => a.Committed) == 1 && accepted == State(m), "two valid transactions cannot overwrite the same snapshot");
    }

    private static void Budgets()
    {
        foreach (var limits in new[] {
            new CircuitTrialLimits { MaximumInstructions = 1 }, new CircuitTrialLimits { MaximumEvents = 1 },
            new CircuitTrialLimits { MaximumMemoryBytes = 1 }, new CircuitTrialLimits { MaximumLinks = 1 },
            new CircuitTrialLimits { MaximumNeurons = 2 }, new CircuitTrialLimits { MaximumProgramBytes = 2 },
            new CircuitTrialLimits { MaximumPendingEvents = 1 }, new CircuitTrialLimits { MaximumAuditRecords = 1 } })
        {
            var m = Build(limits: limits); var state = State(m); Act(m); Act(m, 1, 2);
            Check(state == State(m) && !m.ReadCircuitAudit().Single().Committed, "exhausted budget leaves circuit byte-identical");
            Check(m.ReadCircuitAudit().Single().Instructions <= limits.MaximumInstructions, "trial work cannot overshoot instruction cap");
        }
        var capped = Build(limits: new CircuitTrialLimits { MaximumCandidates = 1 }); Act(capped); Act(capped, 0, 2);
        Check(capped.ReadCircuitAudit().Count == 1 && capped.ReadAudit().Any(e => e.Operation == "circuit-budget"), "candidate cap includes invalid attempts");
        var outputs = Build(limits: new CircuitTrialLimits { MaximumOutputs = 4 });
        try { outputs.Environment.SetCircuitTraining(Enumerable.Repeat(Experiment006CircuitFixture.Training()[0], 5).ToArray()); throw new Exception("output budget missing"); }
        catch (ArgumentOutOfRangeException) { }
    }

    private static void IsolationAndReplay()
    {
        var m = Build(); var before = State(m); Act(m);
        var a = m.ReadCircuitAudit().Single();
        Check(a.ExecutionValid && a.TrainingScore == 4 && before == State(m), "trial does not leak RAM/links/inboxes");
        Check(a.Instructions > 0 && m.GetStatistics().ExecutedInstructions > a.Instructions, "all fork/replay instructions charged to author");
        Check(a.Evaluations.Length == 8 && a.Evaluations.All(e => e.Valid), "four cases, two real VM replays each");
        Check(CircuitReplayVerifier.Matches(a.Evaluations[0], a.Evaluations[1]), "actual replay identity");
        Check(!CircuitReplayVerifier.Matches(a.Evaluations[0], a.Evaluations[1] with { Output = 99 }), "divergent replay rejected");
        Act(m, 1, 2);
        Check(m.ReadMemory(1).All(b => b == 0) && !m.CaptureProtocolSnapshot().Inboxes.Any(i => i.Target == 1), "accept never imports scratch RAM or inboxes");
        Check(m.GetStatistics().PendingSpikes == 0, "accept never imports scratch queue");
        Check(m.ReadAudit().Where(e => e.Operation == "circuit-commit").All(e => e.Origin == "Neuron" && e.Actor == 3 && e.InstructionOffset >= 0), "commit author and PC provenance");

        m = Build(limits: new CircuitTrialLimits { FeedbackEnabled = false }); Act(m);
        Check(m.ReadCircuitAudit().Single().TrainingScore == 4 && m.ReadMemory(3)[251] == 0, "no-feedback hides score, not validity");
        m = Build();
        var training = Experiment006CircuitFixture.Training(); m.Environment.SetCircuitTraining(training);
        training[0].Inputs[0] = new(0, 255); Act(m);
        Check(m.ReadCircuitAudit().Single().TrainingScore == 4, "training authority deep-copies caller arrays");
        // A valid computation can still have zero semantic correctness; these outcomes are distinct.
        m = Build(new BytecodeAssembler().Assemble("HALT")); Act(m);
        Check(m.ReadCircuitAudit().Single().ExecutionValid && m.ReadCircuitAudit().Single().TrainingScore == 0, "valid execution is not task correctness");
    }

    private static void Boundaries()
    {
        var author = Experiment006CircuitFixture.Author(ValidCode);
        var m = Experiment006CircuitFixture.Create(author);
        m.Core.Connect(0, 4, 1); m.Core.Freeze(); m.Environment.SetCircuitTraining(Experiment006CircuitFixture.Training());
        var before = State(m); Act(m);
        Check(before == State(m) && m.ReadCircuitAudit().Single().Status.Contains("boundary"), "crossing edge rejected");
        m = Build();
        m.Environment.ScheduleV2(0, 1, 1, 4, 6); var pending = State(m); Act(m);
        Check(pending == State(m) && m.ReadCircuitAudit().Single().Status.Contains("quiescent"), "queued member input blocks snapshot");
        var malformed = Experiment006CircuitFixture.Descriptor[..^1];
        m = Experiment006CircuitFixture.Create(Experiment006CircuitFixture.Author(ValidCode, malformed));
        m.Core.Freeze(); m.Environment.SetCircuitTraining(Experiment006CircuitFixture.Training()); Act(m);
        Check(!m.ReadCircuitAudit().Single().ExecutionValid, "truncated topology descriptor rejected");
    }

    private static void EntireLiveMemoryIsolation()
    {
        foreach (var code in new[] { ValidCode, new BytecodeAssembler().Assemble("CTRIAL R0 R1\nHALT") })
        {
            var author = Experiment006CircuitFixture.Author(code)
                .Replace("CCOMMIT R0\nSTR 250 R0\nHALT", "CTRIAL R0 R1\nHALT", StringComparison.Ordinal)
                .Replace("CTRIAL R2 R3\nSTR 249 R2\nSTR 251 R3\nHALT", "HALT", StringComparison.Ordinal);
            var m = Experiment006CircuitFixture.Create(author);
            m.Core.Freeze(); m.Environment.SetCircuitTraining(Experiment006CircuitFixture.Training()); Act(m);
            string Memories() => JsonSerializer.Serialize(new {
                Neurons = m.CaptureSnapshot().Neurons.Select(n => new { n.Id, n.Program, n.Memory, n.Candidate, n.SavedProgram }),
                Links = m.CaptureSnapshot().Synapses
            });
            var before = Memories(); Act(m, 1, 2);
            Check(before == Memories(), "CTRIAL preserves every live program/RAM/code buffer/link, including issuer");
            Check(m.ReadCircuitAudit().Single().LiveBeforeTrialSha256 == m.ReadCircuitAudit().Single().LiveAfterTrialSha256,
                "private forks leave exact scoped state unchanged on both success and VM fault");
        }
    }

    private static void AdditionalCapsAndGraphOnly()
    {
        var author = Experiment006CircuitFixture.Author(ValidCode);
        var m = Experiment006CircuitFixture.Create(author, new CircuitTrialLimits { MaximumOpenProposals = 1 });
        m.Core.InstallProgram(4, new BytecodeAssembler().Assemble(author, 4096), true);
        m.Core.Freeze(); m.Environment.SetCircuitTraining(Experiment006CircuitFixture.Training()); Act(m); Act(m, 0, 1, 4);
        Check(m.ReadCircuitAudit()[1].Status.Contains("Open proposal"), "concurrent snapshot storage bounded");

        var twice = author.Replace("STR 251 R3\nHALT", "STR 251 R3\nCTRIAL R4 R5\nSTR 252 R4\nHALT", StringComparison.Ordinal);
        m = Experiment006CircuitFixture.Create(twice);
        m.Core.Freeze(); m.Environment.SetCircuitTraining(Experiment006CircuitFixture.Training()); Act(m);
        Check(m.ReadMemory(3)[252] == 0 && m.ReadCircuitAudit().Single().Evaluations.Length == 8, "one evaluation per proposal prevents budget bypass");

        m = Experiment006CircuitFixture.Create(author, options: Experiment006CircuitFixture.Options with { MaximumSynapses = 2 });
        m.Core.InstallProgram(5, new BytecodeAssembler().Assemble("CONST R0 6\nCONST R1 255\nLINK R0 R1\nHALT"), true);
        m.Core.Freeze(); m.Environment.SetCircuitTraining(Experiment006CircuitFixture.Training()); Act(m); Act(m, 0, 1, 5);
        var before = State(m); Act(m, 1, 2);
        Check(before == State(m) && m.GetStatistics().ActiveSynapses == 1 && m.ReadCircuitAudit().Single().Status.Contains("link budget"),
            "global link capacity conflict cannot partially publish a circuit");

        var descriptor = Experiment006CircuitFixture.Descriptor; descriptor[5] = 255;
        m = Experiment006CircuitFixture.Create(Experiment006CircuitFixture.Author(ValidCode, descriptor));
        m.Core.Freeze(); m.Environment.SetCircuitTraining(Experiment006CircuitFixture.Training());
        var original = m.ReadProgram(1); Act(m); Act(m, 1, 2);
        Check(m.ReadCircuitAudit().Single().Committed && m.ReadProgram(1).SequenceEqual(original) && m.GetStatistics().ActiveSynapses == 2,
            "topology-only proposals preserve the installed program");
        try { m.Core.ConfigureCircuitTrials(new()); throw new Exception("Core reconfiguration after freeze"); }
        catch (InvalidOperationException) { }
    }

    private static void Permissions()
    {
        foreach (var options in new[] { Experiment006CircuitFixture.Options with { SelfModificationEnabled = false },
            Experiment006CircuitFixture.Options with { StructuralPlasticityEnabled = false } })
        {
            var m = Experiment006CircuitFixture.Create(Experiment006CircuitFixture.Author(ValidCode), options: options);
            m.Core.Freeze(); m.Environment.SetCircuitTraining(Experiment006CircuitFixture.Training()); Act(m); Act(m, 1, 2);
            Check(!m.ReadCircuitAudit().Single().Committed, "permissions enforced for transactional publication");
        }
    }
}
