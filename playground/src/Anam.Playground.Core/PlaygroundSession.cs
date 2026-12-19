namespace Anam.Playground;

/// <summary>
/// The whole playground state: one Adam, or two copies forked from a kept checkpoint.
/// Every rule the page enforces (one prediction per card, shared inputs for both copies,
/// bounded sessions) lives here so it can be tested without a browser.
/// </summary>
public sealed class PlaygroundSession
{
    /// <summary>Total cards per session, across all copies. Far below the machine's audit limit.</summary>
    public const int MaxTrials = 600;

    private Adam adam = new();
    private Adam? checkpoint;
    private Adam? a;
    private Adam? b;
    private int pendingPair;   // 0: none, 1: both copies predicted and wait for the same answer

    public bool Split => a is not null;
    public int TotalTrials { get; private set; }

    public Adam Single => Split ? throw Rule("split", "There are two copies right now.") : adam;
    public Adam CopyA => a ?? throw Rule("not-split", "Make two copies first.");
    public Adam CopyB => b ?? throw Rule("not-split", "Make two copies first.");
    public Adam? Checkpoint => checkpoint;

    // ---- One Adam ---------------------------------------------------------------------------

    public Decision Predict(int cue)
    {
        Budget();
        return Single.Predict(cue);
    }

    public Feedback Observe(int desiredAction)
    {
        var feedback = Single.Observe(desiredAction);
        TotalTrials++;
        return feedback;
    }

    /// <summary>New rule: clears the task answers and keeps the learned preference.</summary>
    public LearnerView NewRule()
    {
        adam = Single.Fork(keepPreference: true);
        return adam.View;
    }

    /// <summary>Start over: a brand-new learner with no experience at all.</summary>
    public LearnerView StartOver()
    {
        adam = new Adam();
        checkpoint = a = b = null;
        pendingPair = 0;
        TotalTrials = 0;
        return adam.View;
    }

    // ---- Two copies -------------------------------------------------------------------------

    /// <summary>
    /// Copies Adam twice at a finished trial: A keeps RAM[0], B has it cleared. Both forget task answers.
    /// The original stays as a checkpoint so the same split can be replayed under another rule.
    /// </summary>
    public (LearnerView A, LearnerView B) SplitCopies()
    {
        var source = Single;
        if (source.Pending) throw Rule("pending", "Finish the current card before copying Adam.");
        checkpoint = source;
        a = source.Fork(keepPreference: true);
        b = source.Fork(keepPreference: false);
        pendingPair = 0;
        return (a.View, b.View);
    }

    /// <summary>Both copies see the same card, each predicting exactly once.</summary>
    public (Decision A, Decision B) PredictBoth(int cue)
    {
        Budget();
        if (pendingPair != 0) throw Rule("pending", "Both copies are waiting for the same answer.");
        var da = CopyA.Predict(cue);
        var db = CopyB.Predict(cue);
        pendingPair = 1;
        return (da, db);
    }

    /// <summary>One shared answer, given only after both predictions are visible.</summary>
    public (Feedback A, Feedback B) ObserveBoth(int desiredAction)
    {
        if (pendingPair == 0) throw Rule("no-prediction", "Show both copies a card first.");
        var fa = CopyA.Observe(desiredAction);
        var fb = CopyB.Observe(desiredAction);
        pendingPair = 0;
        TotalTrials++;
        return (fa, fb);
    }

    /// <summary>Back to the moment of the split: fresh A and B from the same checkpoint.</summary>
    public (LearnerView A, LearnerView B) Rewind()
    {
        var source = checkpoint ?? throw Rule("not-split", "Make two copies first.");
        a = source.Fork(keepPreference: true);
        b = source.Fork(keepPreference: false);
        pendingPair = 0;
        return (a.View, b.View);
    }

    /// <summary>Leave the comparison and continue with the Adam from before the split.</summary>
    public LearnerView Rejoin()
    {
        adam = checkpoint ?? throw Rule("not-split", "Make two copies first.");
        checkpoint = a = b = null;
        pendingPair = 0;
        return adam.View;
    }

    // ---- Recordings --------------------------------------------------------------------------

    /// <summary>
    /// The instruction-level replay of the last card or lesson for <paramref name="who"/>:
    /// <c>adam</c> with one Adam, <c>a</c> or <c>b</c> with two copies.
    /// </summary>
    public ActivationTrace? Trace(string who, string kind) => who switch
    {
        "adam" => Single.Trace(kind),
        "a" => CopyA.Trace(kind),
        "b" => CopyB.Trace(kind),
        _ => throw Rule("bad-trace", "Unknown learner."),
    };

    private void Budget()
    {
        if (TotalTrials >= MaxTrials)
            throw Rule("budget", $"This session has reached {MaxTrials} cards. Start over to keep playing.");
    }

    private static PlaygroundRuleException Rule(string code, string message) => new(code, message);
}
