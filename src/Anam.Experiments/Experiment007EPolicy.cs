namespace Anam.Experiments;

/// <summary>Frozen-policy identifiers, independent of evaluator task labels.</summary>
public enum Experiment007EPolicy
{
    /// <summary>Feedback-independent systematic traversal.</summary>
    Systematic,
    /// <summary>Feedback-independent recent fragments.</summary>
    Recency,
    /// <summary>Aggregate-fitness retention.</summary>
    Fitness,
    /// <summary>Fitness retention with distinct-behavior admission on ties.</summary>
    Behavior
}
