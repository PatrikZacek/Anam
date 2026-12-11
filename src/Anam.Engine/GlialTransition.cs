namespace Anam.Engine;

/// <summary>Detached bounded transition evidence, sufficient to replay a regulatory update.</summary>
public sealed record GlialTransition(byte Domain, byte Endpoint, GlialObservation Input,
    string Before, string After, GlialSignal Signal, string Reason)
{
    /// <summary>Reference record's immutable episode identity, zero when no controlled reference exists.</summary>
    public ushort ReferenceCandidate { get; init; }
    /// <summary>Other endpoint held fixed during a single-endpoint intervention, or zero if inapplicable.</summary>
    public byte UnchangedEndpoint { get; init; }
    /// <summary>Exact staged-program SHA256 from existing provenance; diagnostic only, never used as reward.</summary>
    public string? UnchangedProgramSha256 { get; init; }
    /// <summary>Archive births at the advice boundary, used to independently verify identity binding.</summary>
    public ushort FirstArchiveIdentity { get; init; }
    /// <summary>Second archive birth at the advice boundary.</summary>
    public ushort SecondArchiveIdentity { get; init; }
    /// <summary>Advice packet before control suppression, including the current-candidate admission bit.</summary>
    public byte BoundAdvice { get; init; }
    /// <summary>Packet actually sent by this domain after sham or other control suppression.</summary>
    public byte EmittedAdvice { get; init; }
}
