namespace Anam.Engine;
/// <summary>Supplements the unchanged v1 queue snapshot with ordered wire metadata and inbox state.</summary>
public sealed record ProtocolSnapshotV2(MachineSnapshot Machine, SpikeInboxSnapshotV2[] Inboxes, SpikeEnvelopeV2[] PendingEnvelopes);
