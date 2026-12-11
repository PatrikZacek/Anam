namespace Anam.Engine;
/// <summary>Pending event in deterministic time and sequence order.</summary>
public sealed record EventStateSnapshot(long Tick,long Sequence,int Target,byte Value,SpikeKind Kind);
