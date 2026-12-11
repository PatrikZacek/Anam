namespace Anam.Core;

/// <summary>Generates candidate neuron programs and a synapse graph from an experiment task.</summary>
public interface ICoreProgrammer
{
    /// <summary>Provider label that distinguishes actual model inference from reference fixtures.</summary>
    string Name { get; }

    /// <summary>Creates a complete programming proposal, optionally considering prior errors.</summary>
    Task<CorePlan> ProposeAsync(CoreRequest request, CancellationToken cancellationToken = default);
}
