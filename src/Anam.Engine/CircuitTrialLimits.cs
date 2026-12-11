namespace Anam.Engine;

/// <summary>Immutable opt-in circuit trial resource/feedback contract, configured before Core freeze.</summary>
public sealed record CircuitTrialLimits
{
    /// <summary>Explicit 007G diagnostic only: version 1 reads request kind at author RAM[244] (0=local,1=joint) and endpoint at RAM[153] (0=first,3=second). Zero preserves all legacy semantics.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int DirectLocalScoreVersion { get; init; }
    /// <summary>Version 1 preserves the original 128-attempt maximum; opt-in version 2 permits at most 256 attempts for 006D.</summary>
    public int ContractVersion { get; init; } = 1;
    /// <summary>Maximum members of a proposed closed circuit.</summary>
    public int MaximumNeurons { get; init; } = 4;
    /// <summary>Maximum proposed and resulting circuit links.</summary>
    public int MaximumLinks { get; init; } = 8;
    /// <summary>Maximum candidate bytes (also bounded by STAGE's byte length).</summary>
    public int MaximumProgramBytes { get; init; } = 255;
    /// <summary>All attempts, including invalid descriptors, count against this machine-lifetime cap.</summary>
    public int MaximumCandidates { get; init; } = 64;
    /// <summary>Maximum simultaneously open author transactions.</summary>
    public int MaximumOpenProposals { get; init; } = 4;
    /// <summary>Combined VM work for both deterministic replays and all public cases.</summary>
    public int MaximumInstructions { get; init; } = 4096;
    /// <summary>Combined scheduler events across all public cases and replays.</summary>
    public int MaximumEvents { get; init; } = 128;
    /// <summary>Maximum fork queue entries.</summary>
    public int MaximumPendingEvents { get; init; } = 32;
    /// <summary>Maximum public outputs per trial.</summary>
    public int MaximumOutputs { get; init; } = 16;
    /// <summary>Logical snapshot plus working-fork byte capacity; excludes CLR overhead and detached audit evidence.</summary>
    public int MaximumMemoryBytes { get; init; } = 262144;
    /// <summary>Maximum trace entries per replay; evidence remains bounded by candidates, outputs and this cap.</summary>
    public int MaximumAuditRecords { get; init; } = 256;
    /// <summary>Logical ticks allowed per public case.</summary>
    public int TicksPerCase { get; init; } = 8;
    /// <summary>Only this designated neuron's RAM[0..3] can supply value, readiness and correlation.</summary>
    public int OutputNeuron { get; init; } = 1;
    /// <summary>When false, VM receives zero score while validity is still exposed.</summary>
    public bool FeedbackEnabled { get; init; } = true;
    /// <summary>Zero preserves legacy feedback; v1 writes scalar pairs; opt-in v2 writes multi-endpoint records without labels or score.</summary>
    public int BehaviorVersion { get; init; }
    /// <summary>Start of the opt-in response. V1 includes scalar pairs and cost; V2 uses the BehaviorResponseV2 layout.</summary>
    public int BehaviorAddress { get; init; }
    /// <summary>Public observation capacity, independent of target values; overflow makes the response unavailable.</summary>
    public int BehaviorCapacity { get; init; } = 4;
    /// <summary>Opt-in version-3 audit of VM indirect RAM writes; no additional learner feedback.</summary>
    public bool TraceIndirectWrites { get; init; }
    /// <summary>Contract-4 ordered output mapping; legacy contracts continue using OutputNeuron alone.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int[]? OutputEndpoints { get; init; }
    /// <summary>Zero preserves legacy publication; version 1 enables descriptor-v2 staging and atomic program sets under joint trial contract 4.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int MultiProgramVersion { get; init; }
    /// <summary>Per-author program-slot capacity; zero when disabled, 1..8 when enabled.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int MaximumStagedPrograms { get; init; }
    /// <summary>Per-author aggregate bytecode capacity; zero when disabled, at most 2040 when enabled.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int MaximumStagedBytes { get; init; }
    internal int BehaviorBytes => BehaviorVersion == 2 ? BehaviorResponseV2.Size(BehaviorCapacity, OutputEndpoints!.Length) : 4 + 2 * BehaviorCapacity;
    internal void Validate(int population)
    {
        if(DirectLocalScoreVersion is not (0 or 1)||DirectLocalScoreVersion==1&&(ContractVersion!=4||OutputEndpoints?.Length!=2))
            throw new ArgumentOutOfRangeException(nameof(DirectLocalScoreVersion));
        if (MultiProgramVersion is not (0 or 1) ||
            (MultiProgramVersion == 0 ? MaximumStagedPrograms != 0 || MaximumStagedBytes != 0 :
                ContractVersion != 4 || MaximumStagedPrograms is < 1 or > 8 || MaximumStagedBytes is < 1 or > 2040) ||
            ContractVersion is not (1 or 2 or 3 or 4) || BehaviorVersion is not (0 or 1 or 2) || (TraceIndirectWrites && ContractVersion is not (3 or 4)) ||
            (ContractVersion == 4 ? OutputEndpoints == null || OutputEndpoints.Length is < 1 or > 8 || OutputEndpoints.Distinct().Count() != OutputEndpoints.Length || OutputEndpoints.Any(i => i < 0 || i >= population) || OutputNeuron != OutputEndpoints[0] : OutputEndpoints != null) ||
            (BehaviorVersion == 2 && ContractVersion != 4) || (BehaviorVersion == 1 && ContractVersion != 3) ||
            (BehaviorVersion != 0 && (ContractVersion is not (3 or 4) || BehaviorCapacity is < 1 or > 16 || BehaviorAddress < 0 || BehaviorAddress + BehaviorBytes > 256)) || MaximumNeurons is < 1 or > 8 || MaximumLinks is < 1 or > 32 ||
            MaximumProgramBytes is < 1 or > 255 || (MaximumCandidates < 1 || MaximumCandidates > (ContractVersion >= 2 ? 256 : 128)) ||
            MaximumOpenProposals is < 1 or > 8 || MaximumInstructions is < 1 or > 65536 ||
            MaximumEvents is < 1 or > 1024 || MaximumPendingEvents is < 1 or > 128 ||
            MaximumOutputs is < 1 or > 32 || MaximumMemoryBytes is < 1 or > 1048576 ||
            MaximumAuditRecords is < 1 or > 1024 || TicksPerCase is < 2 or > 64 ||
            OutputNeuron < 0 || OutputNeuron >= population) throw new ArgumentOutOfRangeException(nameof(CircuitTrialLimits));
    }
}
