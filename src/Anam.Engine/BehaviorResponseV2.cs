namespace Anam.Engine;
/// <summary>Bounded version-2 observation encoding; has no correctness, target label, program or aggregate score field.</summary>
public static class BehaviorResponseV2
{
    /// <summary>Four-byte header plus five bytes per reserved case/endpoint: correlation LE16, endpoint, value, flags.</summary>
    public static int Size(int capacity, int endpoints)
    {
        if (capacity is < 1 or > 16 || endpoints is < 1 or > 8) throw new ArgumentOutOfRangeException(nameof(capacity));
        return checked(4 + 5 * capacity * endpoints);
    }
    /// <summary>Clears destination first; returns false for invalid version, trial, shape or capacity. Flags: ready=1, completed=2, valid=4.</summary>
    public static bool Write(Span<byte> destination, int version, int capacity, IReadOnlyList<int> endpoints,
        IReadOnlyList<OutputObservation[]> rows, bool valid)
    {
        destination.Clear();
        if (version != 2 || !valid || capacity is < 1 or > 16 || endpoints.Count is < 1 or > 8 ||
            endpoints.Any(e => e < 0 || e > 254) || endpoints.Distinct().Count() != endpoints.Count ||
            destination.Length != Size(capacity, endpoints.Count) || rows.Count < 1 || rows.Count > capacity) return false;
        foreach (var row in rows)
            if (row.Length != endpoints.Count || row.Any(o => o.Correlation == 0 || !o.ExecutionValid || !o.Completed) ||
                row.Select(o => o.Correlation).Distinct().Count() != 1 || !row.Select(o => o.Endpoint).SequenceEqual(endpoints)) return false;
        destination[0] = 2; destination[1] = (byte)rows.Count; destination[2] = (byte)endpoints.Count;
        var offset = 4;
        foreach (var row in rows) foreach (var output in row)
        {
            destination[offset++] = (byte)output.Correlation;
            destination[offset++] = (byte)(output.Correlation >> 8);
            destination[offset++] = (byte)output.Endpoint;
            destination[offset++] = output.Ready ? output.Value : (byte)0;
            destination[offset++] = (byte)((output.Ready ? 1 : 0) | (output.Completed ? 2 : 0) | (output.ExecutionValid ? 4 : 0));
        }
        return true;
    }
}
