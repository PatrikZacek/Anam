using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Anam.Cells;
using Anam.Playground.Motion.Signs;
using Anam.Playground.Motion.SixMoves;
using Agent = Anam.Playground.Motion.Signs.Agent;
using Arm = Anam.Playground.Motion.Signs.Arm;

namespace Anam.Playground.Motion.Feedback;

internal sealed record RobotImage(string Variant, NetworkState Network, PathState[] Senses, byte[] Marks);
// Two resumable machines just before the first shown trial, the recorded flags of the three shown trials, and
// the bytes the protected robot had stored after 3,072 trials, when it solved both signs.
internal sealed record FeedbackFile(string Study, string Start, int After, RobotImage[] Robots, byte[] Taught);

/// <summary>What a planner holds. Bytes are the ones in use, a change under test included. Allowance is missing without protection.</summary>
public sealed record PlannerState(string[] Bytes, int? Testing, string? Old, int Lead, int[]? Allowance);
public sealed record FeedbackAttempt(int Cue, string PlannerByte, int Plan, string Command, SignsHand Left, SignsHand Right, bool Hit, double[][] Frames, PlannerState Planner);
public sealed record Heard(bool Planner, bool Left, bool Right);
/// <summary>Event: keep, tolerate, try, count, wait, accept or restore.</summary>
public sealed record Reaction(string Event, int Cue, string From, string To, PlannerState Planner);
public sealed record FeedbackRobot(FeedbackAttempt Attempt, Heard Heard, Reaction Reaction);
public sealed record FeedbackTrial(int Number, int Cue, FeedbackRobot[] Robots);
public sealed record FeedbackStart(string Id, SignsHand[][] Plans, FeedbackTrial[] Trials);
public sealed record VerdictRound(int Number, int Cue, bool Switched, FeedbackAttempt[] Robots);
public sealed record VerdictAnswer(bool Said, bool[] True, Reaction[] Reactions);

/// <summary>
/// That Was a Hit!: two recorded ANAM-039b robots live through the same three trials. Then the visitor judges
/// two fresh robots whose planners start from the same bytes and differ only in when they dare to try a change.
/// The first robot always has no protection, the second has it on every learning neuron.
/// </summary>
public sealed class FeedbackSession
{
    internal const int Shown = 3;
    internal static readonly Shield[] Pair = [Shield.None, Shield.Both];

    // SHA-256 of each example file.
    internal static readonly Dictionary<string, (string Start, string File)> Starts = new()
    {
        ["01"] = ("46362073BCDEE0468D5939C78BB23623-01", "6AC34F9DB0BC639336C77E879D0D2ABF91CFEC077B3B05A4AC02E1BA62112B58"),
        ["02"] = ("46362073BCDEE0468D5939C78BB23623-02", "034FF785A67D4851D0AECE82CB050AFD73736053C1DDF1059162ADECA750BE61"),
    };

    FeedbackFile? file;
    Agent[] judged = [];
    int round, cue;
    bool switched;
    // The attempt on show. A report is about this one and uses it up.
    VerdictRound? pending;

    static string Hex(byte b) => b.ToString("X2");
    internal static PlannerState Look(Agent a, bool guarded)
    {
        bool testing = a.Pending(0);
        var (input, old) = a.Test(0);
        return new([Hex(a.Current(0, 0)), Hex(a.Current(0, 1))], testing ? input : null, testing ? Hex(old) : null,
            testing ? a.Lead(0) : 0, guarded ? [a.Allowance(0, 0), a.Allowance(0, 1)] : null);
    }

    static SixPoint Point((byte X, byte Y) p) => new(p.X - 128, p.Y);
    static SignsHand Hand(Hands h, int arm, int plan, int needed) => new(Point(h.Arm(arm)), Point(Body.Goals[plan].Arm(arm)), Point(Body.Goals[needed].Arm(arm)),
        Body.At(h.Arm(arm), arm, plan), Body.At(h.Arm(arm), arm, needed));
    static FeedbackAttempt Show(int cue, int needed, byte output, Command c, PlannerState planner)
    {
        var ride = Body.Ride(c);
        int plan = output & 1;
        return new(cue, Hex(output), plan, Hex(c.M8) + Hex(c.M9) + Hex(c.M10) + Hex(c.M11),
            Hand(ride.Hands, 0, plan, needed), Hand(ride.Hands, 1, plan, needed), Body.Hit(ride.Hands, needed), ride.Frames, planner);
    }
    // Read from the planner's own memory before and after the report.
    static Reaction React(PlannerState before, PlannerState after, int cue, bool success)
    {
        bool was = before.Testing != null, now = after.Testing != null;
        string what = !was && now ? "try" : was && !now ? success ? "accept" : "restore"
            : was ? before.Lead != after.Lead ? "count" : "wait" : success ? "keep" : "tolerate";
        int at = what is "wait" ? before.Testing!.Value : cue;
        return new(what, at, before.Bytes[at], after.Bytes[at], after);
    }

    public FeedbackStart Open(string name, string json)
    {
        if (!Starts.TryGetValue(name, out var expected)) throw new PlaygroundRuleException("unknown-start", "This lesson has no such start.");
        FeedbackFile opened;
        FeedbackTrial[] trials;
        try
        {
            if (Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json))) != expected.File) throw new InvalidDataException();
            opened = JsonSerializer.Deserialize<FeedbackFile>(json) ?? throw new InvalidDataException();
            trials = Replay(opened);
        }
        catch (Exception e) when (e is not PlaygroundRuleException)
        {
            throw new PlaygroundRuleException("damaged", "The recorded example does not match its fingerprint, so it is not shown.");
        }
        file = opened;
        judged = [];
        pending = null;
        var plans = Enumerable.Range(0, 2).Select(p => new[] { Hand(Body.Goals[p], 0, p, p), Hand(Body.Goals[p], 1, p, p) }).ToArray();
        return new(name, plans, trials);
    }

    // The machines really run the three trials again. Anything that differs from the record is refused.
    internal static FeedbackTrial[] Replay(FeedbackFile f)
    {
        var robots = f.Robots.Select((r, i) =>
        {
            var life = new Life(f.Start, Arm.A, f.After, Agent.Restore(r.Network, Pair[i]), Senses.Restore(r.Senses));
            return Enumerable.Range(0, Shown).Select(k =>
            {
                var before = Look(life.Agent, i == 1);
                var x = life.Step();
                if (x.Marks != r.Marks[k]) throw new InvalidDataException("Replay differs from the record");
                bool Mark(int bit) => (x.Marks & bit) != 0;
                return (x.Cue, Robot: new FeedbackRobot(Show(x.Cue, x.Cue, x.Plan, x.Command, before), new(Mark(2), Mark(16), Mark(32)),
                    React(before, Look(life.Agent, i == 1), x.Cue, Mark(2))));
            }).ToArray();
        }).ToArray();
        return Enumerable.Range(0, Shown).Select(k => new FeedbackTrial(f.After + k + 1, robots[0][k].Cue, robots.Select(r => r[k].Robot).ToArray())).ToArray();
    }

    /// <summary>Two fresh robots with the same stored bytes. Both hear one success for Moon and nothing about Sun yet.</summary>
    public VerdictRound StartVerdicts()
    {
        var f = file ?? throw new PlaygroundRuleException("not-ready", "Load a recorded start first.");
        judged = Pair.Select(s => Agent.Create(f.Taught, s)).ToArray();
        foreach (var a in judged) { a.Plan(0); a.TellPlanner(true); }
        (round, cue, switched) = (0, 0, false);
        return Attempt();
    }
    Agent[] Judged() => judged.Length > 0 ? judged : throw new PlaygroundRuleException("not-ready", "Start your own test first.");

    // The planner gets its next random byte, then the sign. Only a report moves on to the following byte.
    VerdictRound Attempt() => pending = new(round + 1, cue, switched, Judged().Select((a, i) =>
    {
        a.Random(Enumerable.Repeat(Draw.Byte(file!.Start, "fresh0", round), Agent.Units).ToArray());
        byte output = a.Plan(cue);
        var (c, _, _) = Life.Play(a, output & 1);
        return Show(cue, switched ? 1 - cue : cue, output, c, Look(a, i == 1));
    }).ToArray());

    /// <summary>Gives both planners the same report about the attempt they just made. The joints hear nothing. Nothing runs again.</summary>
    public VerdictAnswer Report(bool success)
    {
        var now = pending ?? throw new PlaygroundRuleException("not-ready", "Watch the next attempt first.");
        pending = null;
        var reactions = Judged().Select((a, i) =>
        {
            a.TellPlanner(success);
            return React(now.Robots[i].Planner, Look(a, i == 1), now.Cue, success);
        }).ToArray();
        round++;
        return new(success, now.Robots.Select(r => r.Hit == success).ToArray(), reactions);
    }
    /// <summary>The next attempt, or the same one again under a different sign or rule. Nothing is reported.</summary>
    public VerdictRound Next(int sign, bool rule)
    {
        if (sign is not (0 or 1)) throw new PlaygroundRuleException("bad-request", "There is no such sign.");
        Judged();
        (cue, switched) = (sign, rule);
        return Attempt();
    }
}
