namespace Anam.Engine;
/// <summary>Stored conductance and timing needed to reproduce future decay.</summary>
public sealed record SynapseStateSnapshot(int Source,int Target,float StoredStrength,long LastUpdatedTick);
