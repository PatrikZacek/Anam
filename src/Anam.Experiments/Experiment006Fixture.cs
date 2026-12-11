using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Development-authored communication fixture. Contains no learner and makes no synthesis claim.</summary>
public static class Experiment006Fixture
{
    /// <summary>Public receiver computes 3*left+right, pairing by source and both correlation bytes.</summary>
    public const string Receiver = """
        CORRELATION R6 R7
        LDR R0 2
        SUB R0 R6
        JZ R0 high
        JMP reset
        high: LDR R0 3
        SUB R0 R7
        JZ R0 receive
        reset: CONST R0 0
        STR 1 R0
        STR 6 R0
        STR 7 R0
        STR 2 R6
        STR 3 R7
        receive: SOURCE R0
        READ R1
        JZ R0 left
        CONST R2 2
        SUB R0 R2
        JZ R0 right
        HALT
        left: STR 4 R1
        CONST R0 1
        STR 6 R0
        JMP combine
        right: STR 5 R1
        CONST R0 1
        STR 7 R0
        combine: LDR R0 6
        JZ R0 done
        LDR R0 7
        JZ R0 done
        LDR R0 4
        MOV R1 R0
        ADD R0 R1
        ADD R0 R1
        LDR R1 5
        ADD R0 R1
        STR 0 R0
        CONST R0 1
        STR 1 R0
        done: HALT
        """;

    /// <summary>Creates three active neurons in an explicitly 255-addressable population, freezes Core.</summary>
    public static NeuralMachine Create(bool duplicateSends = false)
    {
        var m = new NeuralMachine(new SimulationOptions
        {
            NeuronCount = 255, SpikeProtocolV2 = true, AuditEnabled = true,
            MaximumAuditRecords = 4096, MaximumPendingEvents = 32, MaximumEventsPerRun = 128,
            MaximumSynapses = 8, InstructionBudget = 128, DecayPerTick = 0, ReinforcementPerSpike = 0
        });
        var assembler = new BytecodeAssembler();
        var sensor = assembler.Assemble("READ R0\nSEND R0\n" + (duplicateSends ? "SEND R0\n" : "") + "HALT");
        m.Core.InstallProgram(0, sensor, true, "Development-authored 006A sensory fixture");
        m.Core.InstallProgram(2, sensor, true, "Development-authored 006A sensory fixture");
        m.Core.InstallProgram(1, assembler.Assemble(Receiver), true, "Development-authored 006A pairing/computation fixture");
        m.Core.Connect(0, 1, 1); m.Core.Connect(2, 1, 1); m.Core.Freeze();
        return m;
    }
}
