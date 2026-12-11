using System.Text.Json;
namespace Anam.Engine;
/// <summary>Pure replay identity check; mismatch invalidates a trial instead of accepting its score.</summary>
public static class CircuitReplayVerifier
{
    /// <summary>Compares all detached execution state, outputs, work and trace records.</summary>
    public static bool Matches(CircuitEvaluation first, CircuitEvaluation second)
        => JsonSerializer.Serialize(first) == JsonSerializer.Serialize(second);
}
