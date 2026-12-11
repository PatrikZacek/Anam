namespace Anam.Engine;
/// <summary>Fixed-slot state; deadline gives inclusive expiration, bitmap preserves source identity through the contract.</summary>
public sealed record CorrelationSlotSnapshot(ushort Correlation, long Deadline, byte ReceivedBitmap, byte[] Values, bool Completed);
