using Anam.Core;

namespace Anam.Tests;

/// <summary>In-memory provider for deterministic tests; does not perform inference.</summary>
internal sealed class DelegatingCoreProgrammer : ICoreProgrammer
{
    private readonly Func<CoreRequest, CorePlan> _generate;

    public string Name => "test-delegate (NOT AI)";

    public DelegatingCoreProgrammer(Func<CoreRequest, CorePlan> generate) => _generate = generate;

    public Task<CorePlan> ProposeAsync(CoreRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_generate(request));
    }
}
