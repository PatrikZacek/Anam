using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Anam.Playground.Motion.Physics;
using Anam.Playground.Motion.SixMoves;

namespace Anam.Playground.Motion.Joints;

internal readonly record struct Ride(double X, double Y, byte Sensor);

// The right arm of the same body. ANAM-038 scores the distance between the hand and a point, ANAM-037 the
// shoulder's own sensor. Neither uses the whole-centimeter boxes of the other lessons.
internal static class Body
{
    internal const double Radius = .08;
    internal const int High = 170, Low = 80, Width = 14;
    // Commands that define the two goals. The goal is where the simulated hand ends.
    internal static readonly (byte M10, byte M11)[] Model = [(U(-110), U(-110)), (U(-60), U(110))];
    static readonly ConcurrentDictionary<(byte, byte), Ride> rides = new();
    internal static readonly (double X, double Y)[] Goals = Model.Select(m => Play(m.M10, m.M11)).Select(r => (r.X, r.Y)).ToArray();
    static byte U(int v) => unchecked((byte)(sbyte)v);

    internal static double Distance(Ride r, int goal) =>
        Math.Sqrt((r.X - Goals[goal].X) * (r.X - Goals[goal].X) + (r.Y - Goals[goal].Y) * (r.Y - Goals[goal].Y));
    internal static bool Hit(Ride r, int cue, int world) => Distance(r, cue ^ world) <= Radius;
    internal static int Band(int cue, int world) => (cue ^ world) == 0 ? High : Low;
    internal static bool InBand(Ride r, int cue, int world) => Math.Abs(r.Sensor - Band(cue, world)) <= Width;

    // One second on flat ground at 300 Hz. The commands stay constant for all 20 control decisions.
    internal static (Ride Ride, double[][] Frames) Second(byte m10, byte m11)
    {
        byte sensor = 0;
        var course = new Course("038", "walk", "paže", 1, 3, .8, .3, 0, [[-20, 0], [20, 0]]);
        var ride = World34.Play(new Plan(course, 300), raw =>
        {
            Array.Clear(raw, 0, 14);
            raw[10] = m10;
            raw[11] = m11;
        }, _ => { }, raw => sensor = raw[42]);
        if (ride.FallTick != null) throw new InvalidDataException("The body fell");
        return (new(ride.Frames[^1][26], ride.Frames[^1][27], sensor), ride.Frames);
    }
    // At most 65,536 different pairs exist, so the cache of end points stays small.
    internal static Ride Play(byte m10, byte m11) => rides.GetOrAdd((m10, m11), k => Second(k.Item1, k.Item2).Ride);

    // The joints are asked at each of the 20 control decisions, as in the studies.
    internal static (byte M10, byte M11) Ask(Agent agent, int cue)
    {
        var c = agent.Act(cue);
        for (int i = 1; i < 20; i++) if (!agent.Act(cue).SequenceEqual(c)) throw new InvalidDataException("Command changed within a trial");
        return (c[0], c.Length > 1 ? c[1] : (byte)0);
    }
}

// ANAM-038: A both joints hear the same report. B both hear a scrambled one. C none. D only the shoulder hears.
// E only the elbow hears. F the elbow hears a scrambled one. G as A, but a lost test does not bring the old byte back.
internal enum Wiring { A, B, C, D, E, F, G }

internal sealed record Exam(string At, int Hits, int Hits0, int Hits1, int AsIs, byte[] Commands);
internal sealed record Row(string Start, string Variant, string Commands, string Hits, string Bits,
    Exam[] Exams, int OneTesting, string First, string Last, string Image);
internal readonly record struct Trial(int Cue, byte M10, byte M11, Ride Ride, bool Hit, bool Said, bool?[] Heard);

/// <summary>One life of ANAM-038, trial by trial.</summary>
internal sealed class Life(string start, Wiring wiring)
{
    internal const int Half = 1536, ExamTrials = 96;
    readonly List<bool> said = [];
    internal Agent Agent { get; } = Agent.Create(Enumerable.Range(0, 4).Select(i => Draw.Byte(start, "birth", i)).ToArray(), wiring != Wiring.G);
    internal int T => said.Count;
    internal int OneTesting { get; private set; }

    internal Trial Step()
    {
        int t = T, world = t < Half ? 0 : 1, cue = Draw.Below(start, "cue", t, 2);
        Agent.Random(Draw.Byte(start, "fresh10", t), Draw.Byte(start, "fresh11", t));
        var (a, b) = Body.Ask(Agent, cue);
        var ride = Body.Play(a, b);
        bool hit = Body.Hit(ride, cue, world), bit = SixMoves.Trials.Noisy(hit, Draw.Unit(start, "noise", t));
        said.Add(bit);
        // A report drawn from the last 32 trials, this one included.
        int from = Math.Max(0, t - 31);
        bool other = said[from + Draw.Below(start, "shuffle", t, t - from + 1)];
        bool?[] heard = wiring switch
        {
            Wiring.A or Wiring.G => [bit, bit],
            Wiring.B => [other, other],
            Wiring.D => [bit, null],
            Wiring.E => [null, bit],
            Wiring.F => [bit, other],
            _ => [null, null],
        };
        Agent.Reward(heard);
        if (Agent.Pending(0) != Agent.Pending(1)) OneTesting++;
        return new(cue, a, b, ride, hit, bit, heard);
    }

    // Learning is off and a command never changes without a report, so 48 exam trials per cue all end alike.
    internal Exam Test(string at, int world)
    {
        int[] Score(Agent x) => Enumerable.Range(0, 2).Select(cue => { var (a, b) = Body.Ask(x, cue); return Body.Hit(Body.Play(a, b), cue, world) ? ExamTrials / 2 : 0; }).ToArray();
        var accepted = Agent.Accepted();
        var commands = accepted.Commands();
        var s = Score(accepted);
        return new(at, s.Sum(), s[0], s[1], Agent.Pending(0) || Agent.Pending(1) ? Score(Agent.Copy()).Sum() : s.Sum(), commands);
    }
    internal string Digest() => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Agent.Image())));

    internal static Row Run(string start, Wiring wiring)
    {
        var life = new Life(start, wiring);
        string first = life.Agent.Program();
        var exams = new List<Exam> { life.Test("birth", 0) };
        StringBuilder commands = new(), hits = new(), bits = new();
        while (life.T < 2 * Half)
        {
            if (life.T == Half) { exams.Add(life.Test("first", 0)); exams.Add(life.Test("swap", 1)); }
            var x = life.Step();
            commands.Append(x.M10.ToString("X2")).Append(x.M11.ToString("X2"));
            hits.Append(x.Hit ? '1' : '0');
            bits.Append(x.Said ? '1' : '0');
        }
        exams.Add(life.Test("second", 1));
        return new(start, wiring.ToString(), commands.ToString(), hits.ToString(), bits.ToString(), exams.ToArray(), life.OneTesting,
            first, life.Agent.Program(), life.Digest());
    }
}

/// <summary>One life of ANAM-037: a single joint whose sensor has to end inside a band.</summary>
internal sealed class SingleLife(string start, bool revert = true)
{
    internal const int Half = 384;
    internal Agent Agent { get; } = Agent.Create([Draw.Byte(start, "birth", 0), Draw.Byte(start, "birth", 1)], revert);
    internal int T { get; private set; }

    internal Trial Step()
    {
        int t = T++, world = t < Half ? 0 : 1, cue = Draw.Below(start, "cue", t, 2);
        Agent.Random(Draw.Byte(start, "fresh", t));
        var (a, _) = Body.Ask(Agent, cue);
        var ride = Body.Play(a, 0);
        bool hit = Body.InBand(ride, cue, world), bit = SixMoves.Trials.Noisy(hit, Draw.Unit(start, "noise", t));
        Agent.Reward(bit);
        return new(cue, a, 0, ride, hit, bit, [bit]);
    }
}
