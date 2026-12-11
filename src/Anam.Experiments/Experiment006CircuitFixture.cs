using System.Text;
using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Development-authored circuit hardware fixture; this byte transcriber is not the synthesis learner.</summary>
public static class Experiment006CircuitFixture
{
    /// <summary>Version-1 descriptor: members 0/1/2, replace program 1, add links 0ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢1 and 2ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢1.</summary>
    public static byte[] Descriptor => [1, 3, 0, 1, 2, 1, 2, 0, 1, 255, 2, 1, 255];

    /// <summary>Bounded hardware options; eight addressable units with four normally programmed.</summary>
    public static SimulationOptions Options => new()
    {
        NeuronCount = 8, SpikeProtocolV2 = true, GeneralizedEditingEnabled = true, SelfModificationEnabled = true,
        MaximumProgramBytes = 4096, InstructionBudget = 8192, MaximumPendingEvents = 32,
        MaximumEventsPerRun = 128, MaximumSynapses = 16, MaximumAuditRecords = 100000,
        AuditEnabled = true, DecayPerTick = 0, ReinforcementPerSpike = 0
    };

    /// <summary>Creates a pre-freeze fixture; caller freezes Core before installing public training data.</summary>
    public static NeuralMachine Create(string author, CircuitTrialLimits? limits = null, SimulationOptions? options = null,
        string authorOrigin = "Development-authored 006B hardware byte-transcription fixture")
    {
        var m = new NeuralMachine(options ?? Options);
        var a = new BytecodeAssembler();
        var sensor = a.Assemble("READ R0\nSEND R0\nHALT");
        m.Core.InstallProgram(0, sensor, true, "Development-authored generic byte forwarding");
        m.Core.InstallProgram(2, sensor, true, "Development-authored generic byte forwarding");
        m.Core.InstallProgram(1, a.Assemble("HALT"), true, "Inert initial receiver");
        m.Core.InstallProgram(3, a.Assemble(author, 4096), true, authorOrigin);
        m.Core.ConfigureCircuitTrials(limits ?? new());
        return m;
    }

    /// <summary>Builds literal RAM writes used only by B hardware fixtures; C uses its separate generic VM mutator.</summary>
    public static string Author(byte[] candidate, byte[]? descriptor = null)
    {
        var b = new StringBuilder("READ R7\nJZ R7 prepare\nCCOMMIT R0\nSTR 250 R0\nHALT\nprepare:\n");
        for (var i = 0; i < candidate.Length; i++) b.AppendLine($"CONST R0 {candidate[i]}\nSTR {i} R0");
        b.AppendLine($"CONST R0 {candidate.Length}\nSTAGE R0");
        var d = descriptor ?? Descriptor;
        for (var i = 0; i < d.Length; i++) b.AppendLine($"CONST R0 {d[i]}\nSTR {192 + i} R0");
        b.AppendLine($"CONST R0 192\nCONST R1 {d.Length}\nCBEGIN R0 R1 R2\nSTR 248 R2\nCTRIAL R2 R3\nSTR 249 R2\nSTR 251 R3\nHALT");
        return b.ToString();
    }

    /// <summary>Four public asymmetric-function samples for validating circuit mechanics only.</summary>
    public static CircuitTrainingCase[] Training() =>
        (from x in new byte[] { 0, 7 } from y in new byte[] { 0, 11 }
         select new CircuitTrainingCase([new(0, x), new(2, y)], (byte)(3 * x + y))).ToArray();

    /// <summary>Delivers an explicit learner event without editing any code or links.</summary>
    public static void Activate(NeuralMachine m, byte command, ushort correlation, int author = 3, CancellationToken token = default)
    {
        if (!m.Environment.ScheduleV2(author, command, correlation, m.CurrentTick + 1, m.CurrentTick + 2))
            throw new InvalidOperationException("Learner stimulus rejected.");
        m.RunUntil(m.CurrentTick + 1, token);
    }
}
