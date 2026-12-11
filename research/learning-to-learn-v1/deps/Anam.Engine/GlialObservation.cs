namespace Anam.Engine;

/// <summary>Permitted local inputs only; no program bytes, genome tokens or correctness labels.</summary>
public readonly record struct GlialObservation(byte Endpoint, ushort Candidate, bool Ready,
    bool Active, uint Behavior, byte ChangedEndpoints, byte AggregateReward,
    byte ReferenceReward);
