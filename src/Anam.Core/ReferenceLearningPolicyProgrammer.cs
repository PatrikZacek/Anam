namespace Anam.Core;

/// <summary>
/// Known-correct finite search policy used ONLY as an infrastructure fixture;
/// this provider is explicitly NOT AI synthesis or spontaneous learning.
/// </summary>
public sealed class ReferenceLearningPolicyProgrammer : ILearningPolicyProgrammer
{
    /// <inheritdoc />
    public string Name => "reference-search-fixture (NOT AI)";

    /// <inheritdoc />
    public Task<LearningPolicyProposal> ProposeAsync(LearningPolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        const string assembly = """
            KIND R2
            JZ R2 compute
            READ R3
            JZ R3 failed
            HALT
            failed:
            PEEK R4 coefficient
            CONST R5 1
            ADD R4 R5
            CONST R6 15
            GT R7 R4 R6
            JZ R7 update
            CONST R4 0
            update:
            POKE coefficient R4
            HALT
            compute:
            READ R0
            coefficient: CONST R1 4
            SUB R0 R1
            SEND R0
            HALT
            """;
        return Task.FromResult(new LearningPolicyProposal(assembly));
    }
}
