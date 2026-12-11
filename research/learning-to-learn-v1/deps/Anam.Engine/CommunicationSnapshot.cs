namespace Anam.Engine;
/// <summary>Versioned diagnostic state, including bounded pending groups and multi-output observations.</summary>
public sealed record CommunicationSnapshot(int Version, ProtocolSnapshotV2 Legacy, CorrelationReceiverSnapshot[] Receivers,
    OutputObservation[][] Observations, int PeakQueueOccupancy, OutputObservationContract? OutputContract, long ExecutionInterruptions);
