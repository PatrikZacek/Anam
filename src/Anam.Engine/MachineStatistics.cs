namespace Anam.Engine;

/// <summary>Read-only metrics collected by the virtual neural machine.</summary>
public sealed record MachineStatistics(
    long CurrentTick,
    int NeuronCount,
    int ProgrammedNeurons,
    int ActiveSynapses,
    int PendingSpikes,
    long DeliveredSpikes,
    long TransmittedSpikes,
    long ExecutedInstructions,
    long Faults,
    long ForgottenPrograms,
    long ProgramWrites = 0);
