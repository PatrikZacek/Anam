using Anam.Engine;
namespace Anam.Experiments;
/// <summary>Charges actual additional work across live training and all diagnostic clones of one case.</summary>
public sealed class Experiment008BWork
{
    /// <summary>Total accepted deliveries, without double-counting inherited checkpoint counters.</summary>
    public long Deliveries {get;private set;}
    /// <summary>Total newly executed virtual instructions.</summary>
    public long Instructions {get;private set;}
    /// <summary>Total emitted audit records, including diagnostics.</summary>
    public long AuditRecords {get;private set;}
    /// <summary>Charges a bounded operation and fails before another batch can start.</summary>
    public void Add(MachineStatistics before,MachineStatistics after,int records){Deliveries+=after.DeliveredSpikes-before.DeliveredSpikes;Instructions+=after.ExecutedInstructions-before.ExecutedInstructions;AuditRecords+=records;if(Deliveries>8192||Instructions>2_000_000||AuditRecords>100000)throw new InvalidOperationException("Whole-case training plus diagnostic budget exceeded.");}
}
