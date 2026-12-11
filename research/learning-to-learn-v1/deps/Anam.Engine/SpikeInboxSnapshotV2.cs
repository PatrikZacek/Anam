namespace Anam.Engine;
/// <summary>Complete detached receiver state including duplicate suppression.</summary>
public sealed record SpikeInboxSnapshotV2(int Target, ushort Correlation, long Deadline, string SeenHex);
