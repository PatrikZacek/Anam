using Anam.L2L;

namespace Anam.Playground;

/// <summary>The two features a card carries. The frozen program calls them axis 0 and axis 1.</summary>
public enum Feature { Color = 0, Shape = 1 }

/// <summary>Cards map to the study's two-bit cues: high bit = color (blue), low bit = shape (square).</summary>
public static class Cards
{
    public static readonly string[] Names = ["Red circle", "Red square", "Blue circle", "Blue square"];
    public static int Color(int cue) => cue >> 1;   // 0 red, 1 blue
    public static int Shape(int cue) => cue & 1;    // 0 circle, 1 square
    public static string Action(int action) => action == 0 ? "Stand" : "Sit";
}

/// <summary>
/// What the neuron's RAM said at the moment it answered. Every field is read from the frozen machine;
/// the scores restate the program's own comparison (|color votes| + preference versus |shape votes|).
/// </summary>
public sealed record Decision(
    int Cue,
    int Action,
    int ColorForecast,
    int ShapeForecast,
    int ColorVotes,
    int ShapeVotes,
    int Preference,
    int ColorScore,
    int ShapeScore,
    Feature Basis,
    bool Tie,
    long Instructions);

/// <summary>What one observed answer changed.</summary>
public sealed record Feedback(
    int Cue,
    int Predicted,
    int Desired,
    bool Correct,
    int PreferenceBefore,
    int PreferenceAfter,
    bool ForecastsDiffered,
    Feature? CreditedFeature,
    int ColorVotes,
    int ShapeVotes,
    long Instructions);

/// <summary>A readable snapshot of the learner between trials.</summary>
public sealed record LearnerView(
    int Preference,
    int ColorVotes,
    int ShapeVotes,
    bool Pending,
    int Trials,
    long Instructions,
    int AuditRecords);

/// <summary>Thrown for an action the experiment does not allow right now (double tap, fork while pending, budget).</summary>
public sealed class PlaygroundRuleException(string code, string message) : InvalidOperationException(message)
{
    public string Code { get; } = code;
}

/// <summary>
/// Adam: a thin, rule-checking wrapper around one frozen <see cref="FeatureLearner"/>.
/// Predict is called exactly once per card and Observe exactly once per prediction.
/// </summary>
public sealed class Adam
{
    /// <summary>The frozen machine keeps at most 160,000 audit rows across a lineage; stop well before it.</summary>
    public const int AuditReserve = 150_000;

    private readonly FeatureLearner learner;
    private readonly int inheritedAudit;
    private Decision? pending;
    private (int Input, int Start, int End)? lastAnswer, lastLesson;

    public Adam() : this(new FeatureLearner("adaptive", 4), 0) { }

    private Adam(FeatureLearner learner, int trials)
    {
        this.learner = learner;
        Trials = trials;
        // Audit rows are never dropped, so a span of resident row indexes names one activation for good.
        inheritedAudit = learner.ResidentAuditRecords - learner.Audit().Count();
    }

    public int Trials { get; private set; }
    public bool Pending => pending is not null;
    public int Preference => learner.Regulator;

    public LearnerView View
    {
        get
        {
            var s = learner.State;
            var w = learner.Work;
            return new(s.Regulator, s.ExpertVotes[0], s.ExpertVotes[1], s.Pending, Trials,
                w.Instructions, learner.ResidentAuditRecords);
        }
    }

    public Decision Predict(int cue)
    {
        if ((uint)cue >= 4) throw new PlaygroundRuleException("bad-card", "Unknown card.");
        if (pending is not null)
            throw new PlaygroundRuleException("pending", "Adam is waiting to hear what he should have done.");
        if (learner.ResidentAuditRecords > AuditReserve)
            throw new PlaygroundRuleException("budget", "This Adam has used his whole recording budget. Start over to continue.");

        var before = learner.State;
        long instructions = learner.Work.Instructions;
        int auditStart = learner.ResidentAuditRecords;
        int action = learner.Predict(cue);
        lastAnswer = (cue, auditStart, learner.ResidentAuditRecords);
        lastLesson = null;
        var s = learner.State;

        // Restate the program's comparison from RAM and refuse to show an explanation that disagrees with the machine.
        int colorScore = Math.Abs(s.ExpertVotes[0]) + s.Regulator;
        int shapeScore = Math.Abs(s.ExpertVotes[1]);
        var basis = shapeScore > colorScore ? Feature.Shape : Feature.Color;
        int chosen = s.ExpertPredictions[(int)basis];
        if (chosen != action || before.Regulator != s.Regulator)
            throw new InvalidOperationException("The decision explanation does not match the machine's output.");

        pending = new Decision(cue, action, s.ExpertPredictions[0], s.ExpertPredictions[1],
            s.ExpertVotes[0], s.ExpertVotes[1], s.Regulator, colorScore, shapeScore, basis,
            colorScore == shapeScore, learner.Work.Instructions - instructions);
        return pending;
    }

    public Feedback Observe(int desiredAction)
    {
        if ((uint)desiredAction >= 2) throw new PlaygroundRuleException("bad-action", "The answer must be Stand or Sit.");
        var decision = pending ?? throw new PlaygroundRuleException("no-prediction", "Show Adam a card first.");
        long instructions = learner.Work.Instructions;
        int auditStart = learner.ResidentAuditRecords;
        learner.Observe(desiredAction);
        lastLesson = (4 + desiredAction, auditStart, learner.ResidentAuditRecords);
        pending = null;
        Trials++;

        var s = learner.State;
        bool differed = decision.ColorForecast != decision.ShapeForecast;
        Feature? credited = !differed ? null
            : decision.ColorForecast == desiredAction ? Feature.Color : Feature.Shape;
        return new Feedback(decision.Cue, decision.Action, desiredAction, decision.Action == desiredAction,
            decision.Preference, s.Regulator, differed, credited, s.ExpertVotes[0], s.ExpertVotes[1],
            learner.Work.Instructions - instructions);
    }

    /// <summary>
    /// The recorded replay of the last card (<c>answer</c>) or of the lesson that followed it (<c>lesson</c>),
    /// rebuilt from this learner's own audit rows. Null if there is none yet.
    /// </summary>
    public ActivationTrace? Trace(string kind)
    {
        var span = kind switch
        {
            "answer" => lastAnswer,
            "lesson" => lastLesson,
            _ => throw new PlaygroundRuleException("bad-trace", "Unknown recording."),
        };
        if (span is not { } s) return null;
        return NeuronTrace.Build(kind, s.Input, learner.Audit().Skip(s.Start - inheritedAudit).Take(s.End - s.Start));
    }

    /// <summary>
    /// A copy at a finished trial boundary. Task answers, fast state and inboxes are cleared;
    /// the learned preference byte RAM[0] survives only when <paramref name="keepPreference"/> is true.
    /// The original is not changed, so it can be forked again later.
    /// </summary>
    public Adam Fork(bool keepPreference)
    {
        if (pending is not null)
            throw new PlaygroundRuleException("pending", "Finish the current card before copying Adam.");
        return new Adam(learner.Fork(keepPreference), 0);
    }
}
