namespace Anam.Engine;
/// <summary>Diagnostic v1 snapshot; omitted neurons are blank, zeroed and inactive. Replay uses the recorded lesson and seed.</summary>
public sealed record MachineSnapshot(int Version,SimulationOptions Options,bool CoreFrozen,long NextSequence,
    MachineStatistics Statistics,int[] ActivatedNeuronIds,NeuronStateSnapshot[] Neurons,SynapseStateSnapshot[] Synapses,EventStateSnapshot[] PendingEvents);
