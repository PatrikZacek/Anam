using Anam.Engine;
namespace Anam.Experiments;
/// <summary>Installs only generic code before irreversible freeze; does not accept task identities or reference programs.</summary>
public static class Experiment006FNetwork
{
    /// <summary>Creates an eight-neuron learner with versioned candidate limits and independent controls.</summary>
    public static NeuralMachine Create(string strategy, int seed, string condition = "full", bool fitnessDiversity = false)
    {
        if (strategy == "original") return Experiment006SynthesisRunner.Initialize(seed, condition);
        var m = new NeuralMachine(Experiment006CircuitFixture.Options with {
            SelfModificationEnabled = condition != "no-code", StructuralPlasticityEnabled = condition != "no-structure"
        });
        var sensor = new BytecodeAssembler().Assemble(Experiment006SynthesisScaffold.Sensor);
        m.Core.InstallProgram(0, sensor, true, "006E generic predicate sensor");
        m.Core.InstallProgram(2, sensor, true, "006E generic predicate sensor");
        m.Core.InstallProgram(1, [(byte)OpCode.Halt], true, "006E inert initial receiver");
        m.Core.InstallProgram(3, Experiment006FScaffold.Compile(strategy, seed, condition, fitnessDiversity), true, "Development-authored generic 006E " + strategy + " VM policy; no target program");
        m.Core.ConfigureCircuitTrials(new CircuitTrialLimits { ContractVersion = 3, TraceIndirectWrites = true, MaximumCandidates = 256, BehaviorVersion = strategy == "systematic" || condition == "aggregate-only" ? 0 : 1, BehaviorAddress = 171, FeedbackEnabled = condition != "no-feedback" });
        m.Core.Freeze(); return m;
    }

    /// <summary>Decodes scalar best score from the selected policy's persistent RAM.</summary>
    public static byte BestScore(NeuralMachine machine, string strategy) => machine.ReadMemory(3)[strategy == "original" ? 221 : 218];
}
