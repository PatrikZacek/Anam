namespace Anam.Core;

/// <summary>Initial Core programmer for a neuron-local learning policy. Not called after freeze.</summary>
public interface ILearningPolicyProgrammer
{
    /// <summary>Provider identifier used to distinguish genuine model generation from a reference fixture.</summary>
    string Name { get; }

    /// <summary>Proposes a complete ISA learning program, without access to sealed evaluation cases.</summary>
    Task<LearningPolicyProposal> ProposeAsync(LearningPolicyRequest request,
        CancellationToken cancellationToken = default);
}
