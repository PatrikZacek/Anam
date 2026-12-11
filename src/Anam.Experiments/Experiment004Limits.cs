using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Fixed, CPU-only budgets for the initial 004 pilot.</summary>
public static class Experiment004Limits
{
    /// <summary>Creates a deterministic substrate without implicit plasticity.</summary>
    public static SimulationOptions Options(bool frozen = false, int neurons = 1000) => new()
    {
        NeuronCount = neurons is >= 3 and <= 1000 ? neurons : throw new ArgumentOutOfRangeException(nameof(neurons)),
        MaximumProgramBytes = 512, MemoryBytes = 256, InstructionBudget = 256,
        MaximumEventsPerRun = 128, MaximumPendingEvents = 128, MaximumSynapses = 128,
        MaximumAuditRecords = 20000, SelfModificationEnabled = true, GeneralizedEditingEnabled = true,
        FrozenProgramsAndSynapses = frozen, AuditEnabled = true, DecayPerTick = 0,
        ReinforcementPerSpike = 0, ForgetAfterTicks = 100000, RecruitmentRadius = 8
    };
}
