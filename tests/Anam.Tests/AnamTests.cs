using Anam.Engine;

namespace Anam.Tests;

/// <summary>Dependency-free executable smoke and invariance tests for experiment 001.</summary>
internal static class AnamTests
{
    private static readonly byte[] Relay =
        [(byte)OpCode.ReadSpike, 0, (byte)OpCode.Transmit, 0, (byte)OpCode.Yield];
    private static readonly byte[] Sink =
        [(byte)OpCode.ReadSpike, 0, (byte)OpCode.StoreMemory, 0, 0, (byte)OpCode.Yield];

    public static int RunAll()
    {
        var tests = new (string Name, Action Test)[]
        {
            ("1000 microcontrollers start blank", CreatesThousandBlankNeurons),
            ("Spike crosses a two-hop graph", TransfersSpikeThroughTwoSynapses),
            ("Idle connections decay and neurons forget", ForgetsDisconnectedScript),
            ("Used synapses remain functional", RepeatedTrafficReinforcesSynapse),
            ("Identical runs produce identical outputs", ReproducesDeterministicExecution),
            ("Runaway scripts are bounded", EnforcesInstructionBudget)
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
                Console.Error.WriteLine($"FAIL {name}: {ex.Message}");
                return 1;
            }
        }

        Console.WriteLine($"All {tests.Length} tests passed.");
        return 0;
    }

    private static void CreatesThousandBlankNeurons()
    {
        var machine = new NeuralMachine();
        Equal(1000, machine.GetStatistics().NeuronCount);
        Equal(0, machine.GetStatistics().ProgrammedNeurons);
        Equal(0, machine.GetStatistics().ActiveSynapses);
    }

    private static void TransfersSpikeThroughTwoSynapses()
    {
        var machine = new NeuralMachine(new SimulationOptions { NeuronCount = 3, DecayPerTick = 0f });
        machine.Core.InstallProgram(0, Relay);
        machine.Core.InstallProgram(1, Relay);
        machine.Core.InstallProgram(2, Sink);
        machine.Core.Connect(0, 1, 1f);
        machine.Core.Connect(1, 2, 1f);
        machine.Core.Stimulate(0, 127);
        machine.RunUntil(3);
        Equal((byte)127, machine.ReadMemory(2)[0]);
        Equal(3L, machine.GetStatistics().DeliveredSpikes);
        Equal(2L, machine.GetStatistics().TransmittedSpikes);
        Equal(0L, machine.GetStatistics().Faults);
    }

    private static void ForgetsDisconnectedScript()
    {
        var machine = new NeuralMachine(new SimulationOptions
        {
            NeuronCount = 3,
            ForgetAfterTicks = 10,
            DecayPerTick = 0.1f
        });
        machine.Core.InstallProgram(0, Relay);
        machine.Core.InstallProgram(1, Sink);
        machine.Core.Connect(0, 1, 0.8f);
        machine.RunUntil(20);
        Equal(0, machine.GetStatistics().ActiveSynapses);
        Equal(0, machine.ReadProgram(0).Length);
        Equal(0, machine.ReadProgram(1).Length);
        Equal(2L, machine.GetStatistics().ForgottenPrograms);
    }

    private static void RepeatedTrafficReinforcesSynapse()
    {
        var machine = new NeuralMachine(new SimulationOptions
        {
            NeuronCount = 3,
            DecayPerTick = 0.01f,
            ReinforcementPerSpike = 0.1f
        });
        machine.Core.InstallProgram(0, Relay, pinned: true);
        machine.Core.InstallProgram(1, Sink);
        machine.Core.Connect(0, 1, 0.5f);
        for (var i = 1; i <= 5; i++)
        {
            machine.Core.Stimulate(0, 100);
            machine.RunUntil(i * 2L);
        }

        Equal(1, machine.GetStatistics().ActiveSynapses);
        True(machine.ReadMemory(1)[0] > 50, "Repeated traffic did not strengthen the connection.");
    }

    private static void ReproducesDeterministicExecution()
    {
        var first = RunFixture();
        var second = RunFixture();
        Equal(first.Output, second.Output);
        Equal(first.Statistics, second.Statistics);
    }

    private static (byte Output, MachineStatistics Statistics) RunFixture()
    {
        var machine = new NeuralMachine(new SimulationOptions { NeuronCount = 4 });
        machine.Core.InstallProgram(0, Relay);
        machine.Core.InstallProgram(1, Sink);
        machine.Core.Connect(0, 1, 0.7f);
        machine.Core.Stimulate(0, 100);
        machine.RunUntil(10);
        return (machine.ReadMemory(1)[0], machine.GetStatistics());
    }

    private static void EnforcesInstructionBudget()
    {
        var machine = new NeuralMachine(new SimulationOptions
        {
            NeuronCount = 3,
            InstructionBudget = 5
        });
        byte[] loop = [(byte)OpCode.Jump, 0, 0];
        machine.Core.InstallProgram(0, loop);
        machine.Core.Stimulate(0, 1);
        machine.RunUntil(1);
        Equal(1L, machine.GetStatistics().Faults);
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"Expected {expected}, got {actual}.");
        }
    }

    private static void True(bool value, string error)
    {
        if (!value)
        {
            throw new InvalidOperationException(error);
        }
    }
}
