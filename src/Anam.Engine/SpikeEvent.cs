namespace Anam.Engine;

/// <summary>Queued stimulus or neuron-to-neuron signal.</summary>
internal readonly record struct SpikeEvent(long Tick, long Sequence, int Target, byte Value, SpikeKind Kind = SpikeKind.Data, SpikeEnvelopeV2? Envelope = null);
