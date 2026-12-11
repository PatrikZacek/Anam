using Anam.Engine;

namespace Anam.Experiments;

/// <summary>Cumulative case ledger, including every clone; only the opt-in audit allowance may differ.</summary>
public sealed class Experiment008C1BWork(int auditLimit = 100000)
{
    private readonly SortedDictionary<string, long[]> _categories = new(StringComparer.Ordinal);
    /// <summary>Explicit case-wide audit allowance; individual VM limits remain unchanged.</summary>
    public int AuditLimit { get; } = auditLimit;
    /// <summary>Totals in deliveries, instructions, VM audit records, evidence records order.</summary>
    public long[] Total { get; } = new long[4];
    /// <summary>Detached category totals, never exposed to the VM.</summary>
    public object Categories => _categories.ToDictionary(x => x.Key, x => x.Value.ToArray());
    /// <summary>Charges incremental work; throws without resetting any accumulated value.</summary>
    public void Add(string category, MachineStatistics before, MachineStatistics after, int audit, int evidence = 1)
    {
        long[] delta = [after.DeliveredSpikes - before.DeliveredSpikes, after.ExecutedInstructions - before.ExecutedInstructions, audit, evidence];
        if (delta.Any(x => x < 0)) throw new InvalidOperationException("Negative work delta.");
        if (!_categories.TryGetValue(category, out var value)) _categories.Add(category, value = new long[4]);
        for (int i = 0; i < 4; i++) { value[i] += delta[i]; Total[i] += delta[i]; }
        if (Total[0] > 8192 || Total[1] > 2000000 || Total[2] + Total[3] > AuditLimit)
            throw new InvalidOperationException($"Cumulative case budget exceeded: {string.Join(',', Total)}; audit cap {AuditLimit}.");
    }
}
