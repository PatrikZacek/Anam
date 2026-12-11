using Anam.Engine;
namespace Anam.Experiments;
/// <summary>Full isolated conventional-baseline trial; the host proposal is never sent to an experimental learner.</summary>
public sealed record Experiment006DBaselineTrial(int Number, CircuitAttempt Trial);
