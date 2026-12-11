namespace Anam.Engine;
/// <summary>Minimal VM-visible validity/feedback with charged work.</summary>
internal readonly record struct CircuitTrialOutcome(byte Valid, byte Score, int Instructions);
