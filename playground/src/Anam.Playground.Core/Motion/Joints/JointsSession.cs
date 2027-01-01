using Anam.Playground.Motion.SixMoves;

namespace Anam.Playground.Motion.Joints;

public sealed record JointPoint(double X, double Y);
/// <summary>The two bytes a joint uses now, and the one it displaced if a change is under test.</summary>
public sealed record JointState(string[] Bytes, int? Testing, string? Old, int Lead);
/// <summary>Event: deaf, keep, try, count, wait, accept, restore, or stuck when a lost test leaves the new byte in place.</summary>
public sealed record JointReport(bool? Heard, string Event, int Cue, string From, string To, JointState Before, JointState After);
/// <summary>Distance is in centimeters. Sensor is the shoulder's own angle reading, 0 to 255.</summary>
public sealed record JointsAttempt(int Number, int Cue, string[] Command, JointPoint Hand, double Distance, int Sensor, bool Hit, double[][] Frames, JointState[] Joints);
public sealed record JointsTrial(JointsAttempt Attempt, bool Said, JointReport[] Joints);
public sealed record JointsStart(JointPoint[] Goals, double Radius, int[] Bands, int Width, JointsTrial[] One, JointsTrial[] Two);
public sealed record JointsAnswer(bool Said, bool True, JointReport[] Joints);

public sealed record PracticeTrace(int Number, int Cue, string[] Command, bool Hit, JointReport[] Joints);
/// <summary>Targets and the stored bytes are in the order of the cues. Left and Right are the places, which trade cues after the switch.</summary>
public sealed record PracticeExam(bool[] Targets, bool Left, bool Right, string[] Shoulder, string[] Elbow, bool MatchesRecord);
public sealed record PracticeSide(string Wiring, int Hits, int Window, int OnlyOneTesting, PracticeTrace[]? Trace, PracticeExam? Exam);
public sealed record JointsPractice(int Trial, int PartEnd, bool Switched, bool PartDone, bool Finished, PracticeSide[] Sides);

/// <summary>
/// One Reward, Two Joints: the first trials of one ANAM-037 and one ANAM-038 life, run again from birth, a free
/// continuation judged by the visitor, and live practice under two ways of wiring the same reward.
/// </summary>
public sealed class JointsSession
{
    internal const string SingleStart = "0C7BDFAC60DC47EFF31F7C3020115A82-02", PairSalt = "8928517BD2053E5C2416012275AD64A1-";
    const int Window = 192, Traced = 8;
    // What the studies recorded for the shown trials. The machines have to repeat it before anything is shown.
    const string SingleCommands = "0DBE37BE", SingleSensors = "8C43B343", SingleSaid = "0110";
    const string PairCommands = "7AC9787275BA360075BA7AC97AC97AC90FDC75BA8DB18DB17AC97AC98DB1", PairSaid = "000000000011001";
    static readonly int[] Shown = [1, 2, 10, 11, 12, 13, 14, 15];

    // SHA-256 of the whole machine after 1,536 and after 3,072 trials.
    internal static readonly Dictionary<(string Start, Wiring Wiring), string[]> Record = new()
    {
        [("01", Wiring.A)] = ["C40F67DB6C9B217362FBE8FCC43B5FA0E587C2B4BFA51A50FCED2C62B703301C", "F538739D01F74E65445757118C7DEE01B160EE23E3CB936504684DDC34645966"],
        [("01", Wiring.D)] = ["F789E698B1EDB7FFE10DD83A478385DF2803CB80B76514D57FA2486FB893770A", "26E9BC9B8DF5641E358BC641D63C9FB08AD7F6E97EE2036B525C5049BA506431"],
        [("01", Wiring.F)] = ["62070C71B2EDDFB7F7271F9A7ED23EF8C93DD88709F4B9528D5ED6610D3EC916", "9CBC9CC22F9702CCA8068B28FD0449694D90ADD84FE288348B1695AD8EAD029D"],
        [("01", Wiring.G)] = ["995BDCBCF377292694445D97CE719E98E654C7D2D377FE959136B83CF1A909E0", "47918FF4B07E5D564159517905ACA39B33B8F77927DF2D5375B5BD651899C8E0"],
        [("02", Wiring.A)] = ["9CA819E41EDFAE3B9153A067958A20523DB50ABB07185D5216BF6A09E105DCDE", "0C588E58C5AECDF4370058D60F9B8E0D66655399600934DD099F6071E7EBB89F"],
        [("02", Wiring.D)] = ["7BEDC0193A523003C3CA26C13CE12DE981A4AA9C737D25553A3F2E81E5D7203D", "52DA4AD23DC12B00DB79C399480CB4F98965EFDBDB2F2442B6C3C3ACF49F1CCE"],
        [("02", Wiring.F)] = ["44E367E2BB3B8F5536C73DEDB544AA30F80588550D9D1C1FC3783C5217EC8B44", "154F5EDCBA6F3746C5B9FCDF03F17D945C0465D2D832F5745D8159299303C930"],
        [("02", Wiring.G)] = ["3BBA89CC476E49EDBCDCB11EDC6F4351EADDB399E41D1BB72441400599647D55", "6B6659ED6A95DDB0D09F5E8101B7A36ADFF98C3643B109398352E65C840EF5D9"],

    };

    static string Hex(byte b) => b.ToString("X2");
    static JointState[] Look(Agent a, int joints) => Enumerable.Range(0, joints).Select(k =>
    {
        bool testing = a.Pending(k);
        var (cue, old) = a.Test(k);
        return new JointState([Hex(a.Current(k, 0)), Hex(a.Current(k, 1))], testing ? cue : null, testing ? Hex(old) : null, testing ? a.Lead(k) : 0);
    }).ToArray();
    // Read from each joint's own memory and program before and after the report.
    static JointReport[] React(JointState[] before, JointState[] after, bool?[] heard, int cue) => before.Select((b, k) =>
    {
        var a = after[k];
        bool was = b.Testing != null, now = a.Testing != null;
        int at = was ? b.Testing!.Value : cue;
        string what = heard[k] is not bool good ? "deaf" : !was ? now ? "try" : "keep"
            : now ? b.Lead != a.Lead ? "count" : "wait" : good ? "accept" : a.Bytes[at] == b.Old ? "restore" : "stuck";
        return new JointReport(heard[k], what, at, b.Bytes[at], a.Bytes[at], b, a);
    }).ToArray();
    static JointPoint Centimeters((double X, double Y) p) => new(Math.Round(100 * p.X, 1), Math.Round(100 * p.Y, 1));
    static JointsAttempt Show(int number, int cue, byte a, byte b, bool hit, int goal, JointState[] joints)
    {
        var (ride, frames) = Body.Second(a, b);
        return new(number, cue, joints.Length > 1 ? [Hex(a), Hex(b)] : [Hex(a)], Centimeters((ride.X, ride.Y)), Math.Round(100 * Body.Distance(ride, goal), 1), ride.Sensor, hit, frames, joints);
    }
    static JointsTrial Play(int number, Agent agent, int joints, Func<Trial> step)
    {
        var before = Look(agent, joints);
        var x = step();
        return new(Show(number, x.Cue, x.M10, x.M11, x.Hit, x.Cue, before), x.Said, React(before, Look(agent, joints), x.Heard, x.Cue));
    }

    public JointsStart Open()
    {
        var single = new SingleLife(SingleStart);
        var one = Enumerable.Range(1, 4).Select(n => Play(n, single.Agent, 1, single.Step)).ToArray();
        var pair = new Life(PairSalt + "01", Wiring.A);
        var two = Enumerable.Range(1, 15).Select(n => Play(n, pair.Agent, 2, pair.Step)).ToArray();
        static string Said(JointsTrial[] t) => string.Concat(t.Select(x => x.Said ? '1' : '0'));
        static string Commands(JointsTrial[] t) => string.Concat(t.SelectMany(x => x.Attempt.Command));
        if (Commands(one) != SingleCommands || Said(one) != SingleSaid || string.Concat(one.Select(t => Hex((byte)t.Attempt.Sensor))) != SingleSensors
            || Commands(two) != PairCommands || Said(two) != PairSaid)
            throw new PlaygroundRuleException("damaged", "These trials differ from the recorded ones, so they are not shown.");
        return new(Body.Goals.Select(Centimeters).ToArray(), 100 * Body.Radius, [Body.Band(0, 0), Body.Band(1, 0)], Body.Width, one, Shown.Select(n => two[n - 1]).ToArray());
    }

    // ── The visitor as the judge ────────────────────────────────────────────────────────────────────────

    Agent? judged;
    // The attempt on show. A report is about this one and uses it up.
    JointsAttempt? pending;
    int next, cue;

    /// <summary>A copy of the robot after trial 14. The pair for target 1 has a lead of two. From here on only the visitor reports.</summary>
    public JointsAttempt StartJudging()
    {
        var life = new Life(PairSalt + "01", Wiring.A);
        while (life.T < 14) life.Step();
        (judged, next, cue) = (life.Agent.Copy(), 14, 0);
        return Attempt();
    }
    Agent Judged() => judged ?? throw new PlaygroundRuleException("not-ready", "Start your own test first.");
    // The study's own random bytes for this trial. Only a report moves on to the next ones.
    JointsAttempt Attempt()
    {
        var a = Judged();
        a.Random(Draw.Byte(PairSalt + "01", "fresh10", next), Draw.Byte(PairSalt + "01", "fresh11", next));
        var (x, y) = Body.Ask(a, cue);
        return pending = Show(next + 1, cue, x, y, Body.Hit(Body.Play(x, y), cue, 0), cue, Look(a, 2));
    }
    /// <summary>One report about the attempt on show, heard by both joints alike. Nothing runs again.</summary>
    public JointsAnswer Report(bool good)
    {
        var now = pending ?? throw new PlaygroundRuleException("not-ready", judged == null ? "Start your own test first." : "Watch the next attempt first.");
        pending = null;
        Judged().Reward(good, good);
        next++;
        return new(good, good == now.Hit, React(now.Joints, Look(Judged(), 2), [good, good], now.Cue));
    }
    public JointsAttempt Next(int target)
    {
        if (target is not (0 or 1)) throw new PlaygroundRuleException("bad-request", "There is no such target.");
        Judged();
        cue = target;
        return Attempt();
    }

    // ── Live practice ───────────────────────────────────────────────────────────────────────────────────

    sealed class Side(string start, Wiring wiring)
    {
        internal readonly Wiring Wiring = wiring;
        internal readonly Life Life = new(start, wiring);
        internal readonly Queue<bool> Recent = new();
        internal readonly List<PracticeTrace> Trace = [];
    }
    Side[] sides = [];
    string practiced = "";

    public JointsPractice StartPractice(string start, string other)
    {
        if (!Enum.TryParse<Wiring>(other, out var wiring) || wiring == Wiring.A || !Record.ContainsKey((start, wiring)))
            throw new PlaygroundRuleException("bad-request", "There is no such comparison.");
        practiced = start;
        sides = [new(PairSalt + start, Wiring.A), new(PairSalt + start, wiring)];
        return Progress();
    }
    /// <summary>Runs both robots in step until the time is up or the part ends. The targets switch after the first part.</summary>
    public JointsPractice Practice(int milliseconds)
    {
        if (sides.Length == 0 || sides[0].Life.T == 2 * Life.Half) throw new PlaygroundRuleException("not-ready", "Start the practice first.");
        int end = sides[0].Life.T < Life.Half ? Life.Half : 2 * Life.Half;
        if (sides[0].Life.T == Life.Half) foreach (var s in sides) s.Recent.Clear();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        do
        {
            foreach (var s in sides)
            {
                bool trace = s.Life.T < Traced;
                var before = trace ? Look(s.Life.Agent, 2) : [];
                var x = s.Life.Step();
                if (trace) s.Trace.Add(new(s.Life.T, x.Cue, [Hex(x.M10), Hex(x.M11)], x.Hit, React(before, Look(s.Life.Agent, 2), x.Heard, x.Cue)));
                s.Recent.Enqueue(x.Hit);
                if (s.Recent.Count > Window) s.Recent.Dequeue();
            }
        }
        while (sides[0].Life.T < end && clock.ElapsedMilliseconds < milliseconds);
        return Progress();
    }
    public void StopPractice() => sides = [];

    // Cue 0 asks for the left target at first and for the right one after the switch.
    internal static (bool Left, bool Right) Places(bool[] byCue, int world) => (byCue[world], byCue[1 - world]);

    JointsPractice Progress()
    {
        int t = sides[0].Life.T, part = t <= Life.Half ? 0 : 1;
        bool done = t is Life.Half or 2 * Life.Half;
        return new(t, (part + 1) * Life.Half, part == 1, done, t == 2 * Life.Half, sides.Select(s =>
        {
            PracticeExam? exam = null;
            if (done)
            {
                var e = s.Life.Test("now", part);
                bool[] hits = [e.Hits0 > 0, e.Hits1 > 0];
                var (left, right) = Places(hits, part);
                exam = new(hits, left, right, e.Commands.Take(2).Select(Hex).ToArray(), e.Commands.Skip(2).Select(Hex).ToArray(), s.Life.Digest() == Record[(practiced, s.Wiring)][part]);
            }
            return new PracticeSide(s.Wiring.ToString(), s.Recent.Count(h => h), s.Recent.Count, s.Life.OneTesting, t >= Traced ? [.. s.Trace] : null, exam);
        }).ToArray());
    }
}
