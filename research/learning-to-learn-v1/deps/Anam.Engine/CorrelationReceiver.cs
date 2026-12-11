namespace Anam.Engine;
internal sealed class CorrelationReceiver
{
    internal CorrelationReceiverContract Contract { get; }
    private readonly CorrelationSlotSnapshot?[] _slots;
    private long _rejected, _duplicates, _expired;
    private int _peak;
    internal CorrelationReceiver(CorrelationReceiverContract contract)
    {
        Contract = contract with { Sources = contract.Sources.ToArray() };
        _slots = new CorrelationSlotSnapshot[contract.Capacity];
    }
    internal void Expire(long tick)
    {
        for (var i = 0; i < _slots.Length; i++)
            if (_slots[i] is { } s && tick > s.Deadline) { if (!s.Completed) _expired++; _slots[i] = null; }
    }
    internal SpikeEnvelopeV2[] Accept(SpikeEnvelopeV2 e, long tick, out string status)
    {
        Expire(tick);
        var source = Array.IndexOf(Contract.Sources, e.Source);
        if (e.Version != 3 || e.Correlation == 0 || e.Kind != SpikeKind.Data || e.Target != Contract.Target || source < 0 || tick > e.Deadline)
        { _rejected++; status = "Rejected malformed/source/expired"; return []; }
        var index = Array.FindIndex(_slots, s => s?.Correlation == e.Correlation);
        if (index < 0)
        {
            index = Array.FindIndex(_slots, s => s == null);
            if (index < 0) { _rejected++; status = "Rejected capacity"; return []; }
            _slots[index] = new(e.Correlation, e.Deadline, 0, new byte[Contract.Sources.Length], false);
            _peak = Math.Max(_peak, _slots.Count(s => s != null));
        }
        var slot = _slots[index]!;
        if (slot.Deadline != e.Deadline) { _rejected++; status = "Rejected deadline mismatch"; return []; }
        if ((slot.ReceivedBitmap & (1 << source)) != 0)
        {
            if (slot.Values[source] == e.Payload) { _duplicates++; status = "Duplicate suppressed"; }
            else { _rejected++; status = "Rejected conflicting duplicate"; }
            return [];
        }
        slot.Values[source] = e.Payload;
        var bits = (byte)(slot.ReceivedBitmap | (1 << source));
        var ready = bits == (1 << Contract.Sources.Length) - 1;
        _slots[index] = slot with { ReceivedBitmap = bits, Completed = ready };
        status = ready ? "Complete group" : "Buffered";
        return ready ? Contract.Sources.Select((s, i) => e with { Source = s, Payload = slot.Values[i] }).ToArray() : [];
    }
    internal CorrelationReceiver DeepClone()
    {
        var copy = new CorrelationReceiver(Contract) { _rejected = _rejected, _duplicates = _duplicates, _expired = _expired, _peak = _peak };
        for (var i = 0; i < _slots.Length; i++) if (_slots[i] is { } s) copy._slots[i] = s with { Values = s.Values.ToArray() };
        return copy;
    }
    internal CorrelationReceiverSnapshot Snapshot() => new(Contract with { Sources = Contract.Sources.ToArray() },
        _slots.Where(s => s != null).Select(s => s! with { Values = s!.Values.ToArray() }).ToArray(), _rejected, _duplicates, _expired, _peak);
}
