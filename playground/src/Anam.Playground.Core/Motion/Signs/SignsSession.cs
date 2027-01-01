using System.Text.Json;
using Anam.Cells;
using Anam.Playground.Motion.SixMoves;

namespace Anam.Playground.Motion.Signs;

internal sealed record MachineImage(string Variant, NetworkState Network, PathState[]? Senses, Exam First, Exam Swap, Exam Early);
// Three resumable machines after 3,072 trials, just before the rule changes, with their recorded exams.
internal sealed record SignsFile(string Study, string Start, MachineImage[] Machines);

public sealed record SignsHand(SixPoint Landed, SixPoint Planned, SixPoint? Required, bool FollowedPlan, bool? Hit);
/// <summary>One no-feedback attempt by a copy. Cue and Hit are missing when a plan was driven directly.</summary>
public sealed record SignsProbe(int? Cue, int Plan, string? PlannerByte, string Command, SignsHand Left, SignsHand Right, bool? Hit, double[][] Frames, bool StateUnchanged);
public sealed record SignsMachine(string[] Planner, string[] Joints);
public sealed record SignsStart(string Id, SignsMachine Before, int HitsWithTestsActive);
public sealed record SignsTrial(int Number, int Cue, string PlannerByte, int Plan, bool LeftFollowed, bool RightFollowed, bool Hit,
    bool Reward, bool LeftSignal, bool RightSignal, string Event, string From, string To, int Lead);
public sealed record SignsResult(string Variant, int SolvedBefore, int SolvedSwapped, int SolvedAfter, int MovementsAfter,
    SignsMachine Before, SignsMachine After, int JointBytesChanged, int HitsWithTestsActive, bool MatchesRecord);
public sealed record SignsPractice(int Trial, int Of, bool Finished, SignsTrial[]? Trials, SignsResult[]? Results);

/// <summary>
/// Switch the Signs: recorded ANAM-039 machines just before the rule change. Switching only changes which
/// movement counts as right for a sign. Practice always starts again from that same moment.
/// </summary>
public sealed class SignsSession
{
    static readonly Arm[] Compared = [Arm.A, Arm.G, Arm.C];

    // SHA-256 of each machine after 3,072 trials, in the order A, G, C.
    internal static readonly Dictionary<string, (string Start, string[] Images)> Starts = new()
    {
        ["01"] = ("53469AA63397B89FF23B15DD8900406F-01", [
            "4D3180CCCAB0EA3155107BD8EA7BC896D88AA9DCBB42F4B272E8CA5BEC173A64",
            "B01FB7063A5F7ED1DEA36B3F34CA133AB43F95DAF771447E75B6AC16D8807306",
            "B13D269769A9AE559E0969BD4CD9CB440F958C4D9E7DD89784ED4F1364790942"]),
        ["02"] = ("53469AA63397B89FF23B15DD8900406F-02", [
            "0ECBCFDA8F6E59800B79D47DF5C638F86D9AD11D479F4BE837BBC4B6AA359E75",
            "BC14FA696F58F82F91AAEC12DEEE84DB80D90B3D0EEFD1F93C0A6B9F3CA28D42",
            "37D071C1464132FC091C12C2F387C0195EE3C329C34BDA150CD769DDD5CE491B"]),
    };

    SignsFile? file;
    // What the robot looked like before the rule change and right after its own practice. Every probe is checked against the one it used.
    string id = "", beforeDigest = "", afterDigest = "";
    Life? before, after;
    Life[]? running;
    readonly List<SignsTrial> trials = [];

    Life Revive(MachineImage m) => new(file!.Start, Enum.Parse<Arm>(m.Variant), Life.Half, Agent.Restore(m.Network), m.Senses == null ? null : Senses.Restore(m.Senses));
    static string Hex(byte b) => b.ToString("X2");
    static SignsMachine Show(byte[] stored) => new(stored.Take(2).Select(Hex).ToArray(), stored.Skip(2).Select(Hex).ToArray());
    static bool Same(Exam a, Exam b) => a.At == b.At && a.Hits == b.Hits && a.Places == b.Places && a.AsIs == b.AsIs && a.Commands.SequenceEqual(b.Commands);

    public SignsStart Open(string name, string json)
    {
        if (!Starts.TryGetValue(name, out var expected)) throw new PlaygroundRuleException("unknown-start", "This lesson has no such start.");
        var old = file;
        try
        {
            file = JsonSerializer.Deserialize<SignsFile>(json) ?? throw new InvalidDataException();
            if (file.Study != "ANAM-039" || file.Start != expected.Start || !file.Machines.Select(m => m.Variant).SequenceEqual(Compared.Select(a => a.ToString()))) throw new InvalidDataException();
            var lives = file.Machines.Select(Revive).ToArray();
            for (int i = 0; i < lives.Length; i++)
                if (lives[i].Digest() != expected.Images[i] || !Same(lives[i].Test("first", 0), file.Machines[i].First) || !Same(lives[i].Test("swap", 1), file.Machines[i].Swap))
                    throw new InvalidDataException();
            (id, before, beforeDigest, after, afterDigest, running) = (name, lives[0], expected.Images[0], null, "", null);
            trials.Clear();
        }
        catch (Exception e) when (e is not PlaygroundRuleException)
        {
            file = old;
            throw new PlaygroundRuleException("damaged", "The recorded example does not match its fingerprint, so it is not shown.");
        }
        return new(id, Show(file.Machines[0].First.Commands), file.Machines[0].First.AsIs);
    }

    Life Need(bool practiced) => (practiced ? after : before) ?? throw new PlaygroundRuleException("not-ready", practiced ? "Practice first." : "Load a recorded start first.");

    /// <summary>Shows a sign to a copy of the robot. The rule is used for scoring only, the robot never receives it.</summary>
    public SignsProbe Ask(int cue, bool switched, bool practiced)
    {
        if (cue is not (0 or 1)) throw new PlaygroundRuleException("bad-request", "There is no such sign.");
        var life = Need(practiced);
        var copy = life.Agent.Accepted();
        byte output = copy.Plan(cue);
        return Ride(life, copy, output & 1, cue, Hex(output), cue ^ (switched ? 1 : 0), practiced);
    }

    /// <summary>Drives one plan directly. The planner is not asked and no sign is shown.</summary>
    public SignsProbe Direct(int plan, bool practiced)
    {
        if (plan is not (0 or 1)) throw new PlaygroundRuleException("bad-request", "There is no such plan.");
        var life = Need(practiced);
        return Ride(life, life.Agent.Accepted(), plan, null, null, null, practiced);
    }

    SignsProbe Ride(Life life, Agent copy, int plan, int? cue, string? output, int? required, bool practiced)
    {
        var (c, _, _) = Life.Play(copy, plan);
        var ride = Body.Ride(c);
        static SixPoint Point((byte X, byte Y) p) => new(p.X - 128, p.Y);
        SignsHand Hand(int a) => new(Point(ride.Hands.Arm(a)), Point(Body.Goals[plan].Arm(a)), required is int r ? Point(Body.Goals[r].Arm(a)) : null,
            Body.At(ride.Hands.Arm(a), a, plan), required is int q ? Body.At(ride.Hands.Arm(a), a, q) : null);
        return new(cue, plan, output, Hex(c.M8) + Hex(c.M9) + Hex(c.M10) + Hex(c.M11), Hand(0), Hand(1),
            required is int g ? Body.Hit(ride.Hands, g) : null, ride.Frames, life.Digest() == (practiced ? afterDigest : beforeDigest));
    }

    public SignsPractice StartPractice()
    {
        Need(false);
        running = file!.Machines.Select(Revive).ToArray();
        (after, afterDigest) = (null, "");
        trials.Clear();
        return new(0, Life.Early, false, null, null);
    }
    public void StopPractice() => running = null;

    /// <summary>128 trials under the switched rule for three machines, with the recorded signs, noise and candidate bytes.</summary>
    public SignsPractice Practice(int milliseconds)
    {
        var lives = running ?? throw new PlaygroundRuleException("not-ready", "Start the practice first.");
        var clock = System.Diagnostics.Stopwatch.StartNew();
        do
        {
            trials.Add(Watch(lives[0]));
            lives[1].Step();
            lives[2].Step();
        }
        while (trials.Count < Life.Early && clock.ElapsedMilliseconds < milliseconds);
        if (trials.Count < Life.Early) return new(trials.Count, Life.Early, false, null, null);
        running = null;
        (after, afterDigest) = (lives[0], lives[0].Digest());
        return new(Life.Early, Life.Early, true, [.. trials], lives.Select((life, i) =>
        {
            var m = file!.Machines[i];
            var exam = life.Test("early", 1);
            return new SignsResult(m.Variant, m.First.Hits / 2, m.Swap.Hits / 2, exam.Hits / 2, exam.Places, Show(m.First.Commands), Show(exam.Commands),
                m.First.Commands.Skip(2).Zip(exam.Commands.Skip(2)).Count(p => p.First != p.Second), exam.AsIs, Same(exam, m.Early));
        }).ToArray());
    }

    // One training trial with what the planner's program did about it, read from the machine before and after.
    static SignsTrial Watch(Life life)
    {
        var a = life.Agent;
        byte[] old = [a.Current(0, 0), a.Current(0, 1)];
        bool testing = a.Pending(0);
        int lead = a.Lead(0), number = life.T - Life.Half + 1;
        var x = life.Step();
        bool now = a.Pending(0);
        int changed = a.Current(0, 0) != old[0] ? 0 : 1;
        bool written = a.Current(0, changed) != old[changed];
        string what = !testing && now ? "try" : testing && !now ? (x.Marks & 2) != 0 ? "accept" : "restore"
            : testing ? a.Lead(0) != lead ? "count" : "wait" : "keep";
        int at = written ? changed : x.Cue;
        bool Mark(int bit) => (x.Marks & bit) != 0;
        return new(number, x.Cue, Hex(x.Plan), x.Input, Mark(4), Mark(8), Mark(1), Mark(2), Mark(16), Mark(32), what, Hex(old[at]), Hex(a.Current(0, at)), now ? a.Lead(0) : 0);
    }
}
