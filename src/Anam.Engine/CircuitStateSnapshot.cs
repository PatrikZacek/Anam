namespace Anam.Engine;
/// <summary>Detached closed-circuit state, including per-neuron change versions and protocol state.</summary>
public sealed record CircuitStateSnapshot(int[] Members, long[] Versions, NeuronStateSnapshot[] Neurons,
    SynapseStateSnapshot[] IncidentLinks, EventStateSnapshot[] PendingEvents, SpikeInboxSnapshotV2[] Inboxes,
    SpikeEnvelopeV2[] PendingEnvelopes)
{
    /// <summary>Opt-in concurrent receiver state for conflict detection.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CorrelationReceiverSnapshot[]? ConcurrentReceivers { get; init; }
}
