namespace Anam.Engine;
/// <summary>Latest-epoch at-most-once receiver; correlation never wraps in one machine lifetime.</summary>
internal sealed class SpikeInboxV2
{
    public ushort Correlation { get; private set; }
    public long Deadline { get; private set; }
    private readonly byte[] _seen = new byte[256];
    public bool Accept(SpikeEnvelopeV2 e)
    {
        if (e.Correlation < Correlation) return false;
        if (e.Correlation > Correlation)
        {
            Correlation = e.Correlation; Deadline = e.Deadline; Array.Clear(_seen);
        }
        if (e.Deadline != Deadline) return false;
        var bit = (byte)(1 << (int)e.Kind);
        if ((_seen[e.Source] & bit) != 0) return false;
        _seen[e.Source] |= bit;
        return true;
    }
    internal SpikeInboxV2 DeepClone()
    {
        var copy = new SpikeInboxV2 { Correlation = Correlation, Deadline = Deadline };
        _seen.CopyTo(copy._seen, 0);
        return copy;
    }
    public SpikeInboxSnapshotV2 Snapshot(int target) => new(target, Correlation, Deadline, Convert.ToHexString(_seen));
}
