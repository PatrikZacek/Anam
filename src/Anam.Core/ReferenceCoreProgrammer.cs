namespace Anam.Core;

/// <summary>Fixed implementation for deterministic infrastructure tests. Not AI and not learning.</summary>
public sealed class ReferenceCoreProgrammer : ICoreProgrammer
{
    /// <inheritdoc />
    public string Name => "reference-fixture (NOT AI)";

    /// <inheritdoc />
    public Task<CorePlan> ProposeAsync(CoreRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request.NeuronCount < 3) throw new ArgumentOutOfRangeException(nameof(request), "Requires three neurons.");
        var first = request.NeuronCount / 7;
        var second = request.NeuronCount / 2;
        var last = request.NeuronCount - 1;
        // Small machine special case avoids duplicate indexes.
        if (first == second || second == last) { first = 0; second = 1; last = 2; }
        var plan = new CorePlan(first, last,
        [
            new NeuronProgram(first, "READ R0\nCONST R1 11\nADD R0 R1\nSEND R0\nHALT"),
            new NeuronProgram(second, "READ R0\nCONST R1 4\nSUB R0 R1\nSEND R0\nHALT"),
            new NeuronProgram(last, "READ R0\nSTR 0 R0\nHALT")
        ],
        [
            new SynapseProposal(first, second, 1f),
            new SynapseProposal(second, last, 1f)
        ]);
        return Task.FromResult(plan);
    }
}
