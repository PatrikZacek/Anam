using Anam.Core;

namespace Anam.Tests;

/// <summary>Controlled model stub that records Core calls to detect sealed-evaluation leakage.</summary>
internal sealed class CountingLearningPolicyProgrammer : ILearningPolicyProgrammer
{
    private readonly Func<LearningPolicyRequest, LearningPolicyProposal> _proposal;

    public CountingLearningPolicyProgrammer(Func<LearningPolicyRequest, LearningPolicyProposal> proposal) =>
        _proposal = proposal;

    public string Name => "test-stub (NOT AI)";

    public int Calls { get; private set; }

    public Task<LearningPolicyProposal> ProposeAsync(LearningPolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        Calls++;
        return Task.FromResult(_proposal(request));
    }
}
