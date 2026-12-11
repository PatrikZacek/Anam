namespace Anam.Engine;
/// <summary>Evaluator-only comparison; expected labels never become part of an observation.</summary>
public static class JointOutputEvaluator
{
    /// <summary>Requires every configured identity exactly once, matching correlation, readiness, completion and validity.</summary>
    public static bool IsCorrect(IReadOnlyList<OutputObservation> actual, ushort correlation, IReadOnlyList<int> endpoints, IReadOnlyList<byte> expected)
        => correlation != 0 && endpoints.Count > 0 && endpoints.Distinct().Count() == endpoints.Count &&
           actual.Count == endpoints.Count && expected.Count == endpoints.Count &&
           endpoints.Select((id, i) => actual.Count(o => o.Endpoint == id && o.Correlation == correlation &&
               o.Ready && o.Completed && o.ExecutionValid && o.Value == expected[i]) == 1).All(x => x);
}
