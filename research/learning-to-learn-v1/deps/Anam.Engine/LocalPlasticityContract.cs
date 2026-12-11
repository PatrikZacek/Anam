namespace Anam.Engine;
/// <summary>Opt-in 008-A hardware permissions. Arrays are copied at configuration; no task decisions live here.</summary>
public sealed record LocalPlasticityContract
{
    /// <summary>Owner of the mutable program region and outgoing paths.</summary>
    public int Owner { get; init; }
    /// <summary>Exact byte offsets permitted to differ from the installed program.</summary>
    public int[] MutableBytes { get; init; } = [];
    /// <summary>Explicitly permitted outgoing targets.</summary>
    public int[] OutgoingTargets { get; init; } = [];
    /// <summary>Permit validated self commits.</summary>
    public bool CodeEnabled { get; init; }
    /// <summary>Permit local LINK requests.</summary>
    public bool SynapsesEnabled { get; init; }
    /// <summary>Lifetime successful changed-commit limit, retained in checkpoints.</summary>
    public int MaximumCommits { get; init; } = 128;
}
