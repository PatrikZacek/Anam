namespace Anam.Engine;
/// <summary>Detached bounded receiver state and explicit delivery counters.</summary>
public sealed record CorrelationReceiverSnapshot(CorrelationReceiverContract Contract, CorrelationSlotSnapshot[] Slots,
    long Rejected, long Duplicates, long Expired, int PeakOccupancy);
