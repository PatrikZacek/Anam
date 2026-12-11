using System.Text.Json;
using Anam.Core;
using Anam.Engine;

namespace Anam.Tests;

/// <summary>Deterministic checks for physical-style, locally executed program mutations.</summary>
internal static class Experiment003Tests
{
    public static int RunAll()
    {
        var tests = new (string Name, Action Test)[]
        {
            ("Core freeze blocks further Core programming", CoreFreezeIsEnforced),
            ("Verifier forbids mutation of opcodes and branch bytes", ForbidsArbitraryProgramWrites),
            ("Feedback updates only a local CONST immediate", MutatesLocalBytecodeOnFeedback),
            ("Disabled plasticity suppresses self-modification", AblationPreventsProgramWrites),
            ("Neuron adapts after Core freeze; both ablations fail", AdaptsAfterFreezingCore),
            ("Duplicate 003 runs are byte-for-byte deterministic", DeterministicOutcome),
            ("Noncanonical Core stage is rejected rather than silently changed", RejectsIncompatibleBootstrap)
        };
        foreach (var (name, test) in tests)
        {
            try
            {
                test();
                Console.WriteLine($"PASS {name}");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"FAIL {name}: {ex}");
                return 1;
            }
        }
        Console.WriteLine($"All {tests.Length} Experiment 003A tests passed.");
        return 0;
    }

    private static void CoreFreezeIsEnforced()
    {
        var machine = new NeuralMachine(new SimulationOptions { NeuronCount = 3, DecayPerTick = 0f });
        var bytecode = new BytecodeAssembler().Assemble("READ R0\nHALT");
        machine.Core.InstallProgram(0, bytecode);
        machine.Core.Freeze();
        Check(machine.Core.IsFrozen, "Core was not frozen.");
        Throws<InvalidOperationException>(() => machine.Core.InstallProgram(1, bytecode));
        Throws<InvalidOperationException>(() => machine.Core.Connect(0, 1));
        Throws<InvalidOperationException>(() => machine.Core.Stimulate(0, 5));
        machine.Environment.Stimulate(0, 5);
        machine.RunUntil(1);
        Equal(1L, machine.GetStatistics().DeliveredSpikes);
    }

    private static void ForbidsArbitraryProgramWrites()
    {
        var assembler = new BytecodeAssembler();
        var invalid = assembler.Assemble("POKE 0 R0\nCONST R1 3\nHALT");
        Throws<FormatException>(() => new BytecodeVerifier().Verify(invalid));
        Throws<FormatException>(() => assembler.Assemble("PEEK R0 200\nHALT"));
    }

    private static void MutatesLocalBytecodeOnFeedback()
    {
        var machine = CreateSingleLearner(true);
        machine.Core.Freeze();
        var before = machine.ReadProgram(0);
        machine.Environment.DeliverFeedback(0, false);
        machine.RunUntil(1);
        var after = machine.ReadProgram(0);
        var changedIndices = Enumerable.Range(0, before.Length)
            .Where(index => before[index] != after[index]).ToArray();
        Equal(1, changedIndices.Length);
        Equal((byte)4, before[changedIndices[0]]);
        Equal((byte)5, after[changedIndices[0]]);
        Equal(1L, machine.GetStatistics().ProgramWrites);
        Equal(0L, machine.GetStatistics().Faults);
    }

    private static void AblationPreventsProgramWrites()
    {
        var machine = CreateSingleLearner(false);
        machine.Core.Freeze();
        var before = machine.ReadProgram(0);
        machine.Environment.DeliverFeedback(0, false);
        machine.RunUntil(1);
        Check(before.SequenceEqual(machine.ReadProgram(0)), "Code was rewritten despite disabled plasticity.");
        Equal(0L, machine.GetStatistics().ProgramWrites);
    }

    private static void AdaptsAfterFreezingCore()
    {
        var plan = new ReferenceCoreProgrammer().ProposeAsync(new CoreRequest("", 1000, 512, 256, null, 1))
            .GetAwaiter().GetResult();
        var report = new Experiment003Runner().Run(plan, "reference-fixture (NOT AI)");
        Check(report.Passed, "Control comparison failed.");
        Check(report.Adaptive.CoreFrozen, "Core must remain frozen.");
        Check(report.Adaptive.Converged, "Local mechanism did not converge.");
        Equal(5, report.Adaptive.HeldOutPassed);
        Equal((byte)4, report.Adaptive.InitialCoefficient);
        Equal((byte)6, report.Adaptive.FinalCoefficient);
        Equal(2L, report.Adaptive.Statistics.ProgramWrites);
        Equal(0, report.NoPlasticity.HeldOutPassed);
        Equal(0, report.NoFeedback.HeldOutPassed);
        Equal(0L, report.NoFeedback.Statistics.ProgramWrites);
        Equal(0L, report.NoPlasticity.Statistics.ProgramWrites);
    }

    private static void DeterministicOutcome()
    {
        var plan = new ReferenceCoreProgrammer().ProposeAsync(new CoreRequest("", 1000, 512, 256, null, 1))
            .GetAwaiter().GetResult();
        var runner = new Experiment003Runner();
        var first = runner.Run(plan, "reference");
        var second = runner.Run(plan, "reference");
        Equal(JsonSerializer.Serialize(first), JsonSerializer.Serialize(second));
    }

    private static void RejectsIncompatibleBootstrap()
    {
        var assembler = new BytecodeAssembler();
        var stage = assembler.Assemble("READ R0\nCONST R1 4\nMOV R2 R0\nSUB R2 R1\nSEND R2\nHALT");
        Throws<FormatException>(() => new AdaptiveStageBootstrapper().Build(stage));
    }

    private static NeuralMachine CreateSingleLearner(bool allowPlasticity)
    {
        var stage = new BytecodeAssembler().Assemble("READ R0\nCONST R1 4\nSUB R0 R1\nSEND R0\nHALT");
        var learner = new AdaptiveStageBootstrapper().Build(stage);
        var machine = new NeuralMachine(new SimulationOptions
        {
            NeuronCount = 3,
            SelfModificationEnabled = allowPlasticity,
            DecayPerTick = 0f
        });
        machine.Core.InstallProgram(0, learner.Bytecode, pinned: true);
        return machine;
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"Expected {expected}, got {actual}.");
    }

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Expected exception {typeof(T).Name}.");
    }
}
