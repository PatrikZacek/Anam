namespace Anam.Engine;

/// <summary>Hardware constraints and substrate parameters for a virtual neural machine.</summary>
public sealed record SimulationOptions
{
    /// <summary>Number of addressable virtual microcontrollers.</summary>
    public int NeuronCount { get; init; } = 1_000;

    /// <summary>Maximum bytecode length stored by a neuron.</summary>
    public int MaximumProgramBytes { get; init; } = 512;

    /// <summary>Local, persistent RAM available to each neuron.</summary>
    public int MemoryBytes { get; init; } = 256;

    /// <summary>Maximum number of instructions executed in response to one spike.</summary>
    public int InstructionBudget { get; init; } = 128;

    /// <summary>Linear reduction of synaptic conductance per simulation tick.</summary>
    public float DecayPerTick { get; init; } = 0.002f;

    /// <summary>Increase in synaptic conductance after successful transmission.</summary>
    public float ReinforcementPerSpike { get; init; } = 0.03f;

    /// <summary>A synapse is pruned if conductance falls below this threshold.</summary>
    public float PruneThreshold { get; init; } = 0.02f;

    /// <summary>Idle time after which an isolated, non-pinned neuron forgets its bytecode.</summary>
    public long ForgetAfterTicks { get; init; } = 10_000;

    /// <summary>Maximum event count in a single RunUntil call to halt runaway feedback loops.</summary>
    public int MaximumEventsPerRun { get; init; } = 1_000_000;

    /// <summary>Allows virtual programs to update only their own CONST immediate operands.</summary>
    public bool SelfModificationEnabled { get; init; } = false;

    /// <summary>Enables transactional code buffers, trials, recruitment and explicit links.</summary>
    public bool GeneralizedEditingEnabled { get; init; }
    /// <summary>Disables all structural changes, including automatic plasticity and forgetting.</summary>
    public bool FrozenProgramsAndSynapses { get; init; }
    /// <summary>Maximum pending events; checked before allocating another event.</summary>
    public int MaximumPendingEvents { get; init; } = 4096;
    /// <summary>Maximum directed synapses.</summary>
    public int MaximumSynapses { get; init; } = 4096;
    /// <summary>Maximum audit records; execution stops before records can be lost.</summary>
    public int MaximumAuditRecords { get; init; } = 20000;
    /// <summary>Enables exact mutation and activation records for research runs.</summary>
    public bool AuditEnabled { get; init; }
    /// <summary>Maximum distance from recruiting neuron, within byte-addressable IDs 0..254.</summary>
    public int RecruitmentRadius { get; init; } = 8;

    /// <summary>Allows recruitment and explicit local link changes independently of code mutation.</summary>
    public bool StructuralPlasticityEnabled { get; init; } = true;

    /// <summary>Opt-in exact-byte v2 SEND; caps the whole population at 255. Default retains legacy behavior.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool SpikeProtocolV2 { get; init; }

    /// <summary>Zero preserves v2; explicit version 3 enables bounded grouped delivery configured per receiver.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int CorrelationProtocolVersion { get; init; }

    internal void Validate()
    {
        if (CorrelationProtocolVersion is not (0 or 3) || (CorrelationProtocolVersion == 3 && !SpikeProtocolV2) || (SpikeProtocolV2 && NeuronCount > 255) || MaximumPendingEvents < 1 || MaximumSynapses < 1 || MaximumAuditRecords < 1 || RecruitmentRadius < 1 ||
            MaximumProgramBytes > 65535 || NeuronCount < 1 || MaximumProgramBytes < 1 || MemoryBytes < 1 ||
            MemoryBytes > 256 || InstructionBudget < 1 || MaximumEventsPerRun < 1 ||
            ForgetAfterTicks < 1 || float.IsNaN(DecayPerTick) || float.IsNaN(ReinforcementPerSpike) ||
            float.IsNaN(PruneThreshold) || DecayPerTick < 0 ||
            ReinforcementPerSpike < 0 || PruneThreshold <= 0 || PruneThreshold >= 1)
        {
            throw new ArgumentOutOfRangeException(nameof(SimulationOptions), "Invalid neural machine parameters.");
        }
    }
}
