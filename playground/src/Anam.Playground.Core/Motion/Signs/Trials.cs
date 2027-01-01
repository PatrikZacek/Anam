using System.Security.Cryptography;
using System.Text;
using Anam.Playground.Motion.SixMoves;

namespace Anam.Playground.Motion.Signs;

// Hits: real successes of four requests with learning off. Places: how many of the four arm movements
// (two arms, two plans) end where they should. AsIs: hits with untested changes left in.
internal sealed record Exam(string At, int Hits, int Places, int AsIs, byte[] Commands);
internal sealed record Row(string Start, string Variant, string Commands, string Plans, string Marks,
    Exam[] Exams, int Falls, string First, string Last, string Image);
// Marks: 1 hit, 2 reward, 4 left at place, 8 right at place, 16 left signal, 32 right signal.
internal readonly record struct Trial(int Cue, int Input, byte Plan, Command Command, Hands Hands, byte Marks, bool Fell);

// One life of ANAM-039, one trial at a time, so a page can stop and look.
internal sealed class Life
{
    internal const int Half = 3072, Early = 128;
    internal readonly string Start;
    internal readonly Arm Arm;
    internal Agent Agent { get; private set; }
    internal Senses? Senses { get; private set; }
    internal int T { get; private set; }

    internal Life(string start, Arm arm, Shield shield = Shield.None)
    {
        if (arm == Arm.F) throw new ArgumentException("The shuffled condition needs its reward history.");
        (Start, Arm) = (start, arm);
        Agent = Agent.Create(Birth(start), shield);
        Senses = arm is Arm.B or Arm.C ? null : new Senses();
    }
    internal Life(string start, Arm arm, int t, Agent agent, Senses? senses) => (Start, Arm, T, Agent, Senses) = (start, arm, t, agent, senses);

    internal static bool Flat(Arm a) => a is Arm.B or Arm.G;
    internal static byte[] Birth(string start) => Enumerable.Range(0, 2 * Agent.Units).Select(i => Draw.Byte(start, "birth", i)).ToArray();
    static byte[] Fresh(string start, int t) => Enumerable.Range(0, Agent.Units).Select(k => Draw.Byte(start, "fresh" + k, t)).ToArray();

    // The joints are asked at each of the 20 control decisions, as in the study. They never change their mind
    // within a trial, so the ride follows from one set of commands.
    internal static (Command Command, Hands Hands, bool Fell) Play(Agent agent, int input)
    {
        var c = agent.Act(input);
        for (int i = 1; i < 20; i++) if (agent.Act(input) != c) throw new InvalidDataException("Command changed within a trial");
        var (hands, fell) = Body.Play(c);
        return (c, hands, fell);
    }

    internal Exam Test(string at, int world)
    {
        bool flat = Flat(Arm);
        int Score(Agent x) => Enumerable.Range(0, 4).Count(i =>
        {
            int cue = i % 2;
            return Body.Hit(Play(x, flat ? cue : x.Plan(cue) & 1).Hands, cue ^ world);
        });
        var accepted = Agent.Accepted();
        var commands = accepted.Commands();
        int hits = Score(accepted), places = 0;
        for (int input = 0; input < 2; input++)
        {
            var h = Play(accepted, input).Hands;
            int place = flat ? input ^ world : input;
            places += (Body.At(h.Arm(0), 0, place) ? 1 : 0) + (Body.At(h.Arm(1), 1, place) ? 1 : 0);
        }
        bool pending = Enumerable.Range(0, Agent.Units).Any(Agent.Pending);
        return new(at, hits, places, pending ? Score(Agent.Copy()) : hits, commands);
    }

    internal Trial Step()
    {
        int t = T++, world = t < Half ? 0 : 1, cue = Draw.Below(Start, "cue", t, 2), input = cue;
        bool flat = Flat(Arm);
        Agent.Random(Fresh(Start, t));
        byte plan = 0;
        if (!flat) { plan = Agent.Plan(cue); input = plan & 1; }
        var (c, hands, fell) = Play(Agent, input);
        bool hit = Body.Hit(hands, cue ^ world);
        bool reward = SixMoves.Trials.Noisy(hit, Draw.Unit(Start, "noise", t));
        bool atLeft = false, atRight = false, left = reward, right = reward;
        if (Senses != null)
        {
            // Only G is told the correct place. The others use the plan they chose.
            (atLeft, atRight) = Senses.Judge(Arm == Arm.G ? cue ^ world : input, c, hands);
            double ul = Draw.Unit(Start, "noiseL", t), ur = Draw.Unit(Start, "noiseR", t);
            (left, right) = (SixMoves.Trials.Noisy(atLeft, ul), SixMoves.Trials.Noisy(atRight, ur));
            if (Arm == Arm.D) left = right = SixMoves.Trials.Noisy(atLeft && atRight, ul);
            if (Arm == Arm.E) (left, right) = (right, left);
        }
        byte marks = (byte)((hit ? 1 : 0) | (reward ? 2 : 0) | (atLeft ? 4 : 0) | (atRight ? 8 : 0) | (left ? 16 : 0) | (right ? 32 : 0));
        Agent.Feedback(flat ? null : reward, left, right);
        return new(cue, input, plan, c, hands, marks, fell);
    }

    internal string Digest() => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Agent.Image() + Senses?.Image())));

    internal static Row Run(string start, Arm arm, Shield? shield = null)
    {
        var life = new Life(start, arm, shield ?? Shield.None);
        string first = life.Agent.Programs();
        var exams = new List<Exam> { life.Test("birth", 0) };
        int n = 2 * Half, falls = 0;
        byte[] commands = new byte[4 * n], plans = new byte[Flat(arm) ? 0 : n], marks = new byte[n];
        for (int t = 0; t < n; t++)
        {
            if (t == Half) { exams.Add(life.Test("first", 0)); exams.Add(life.Test("swap", 1)); }
            if (t == Half + Early) exams.Add(life.Test("early", 1));
            var x = life.Step();
            (commands[4 * t], commands[4 * t + 1], commands[4 * t + 2], commands[4 * t + 3]) = (x.Command.M8, x.Command.M9, x.Command.M10, x.Command.M11);
            if (plans.Length > 0) plans[t] = x.Plan;
            marks[t] = x.Marks;
            if (x.Fell) falls++;
        }
        exams.Add(life.Test("end", 1));
        return new(start, shield switch { null => arm.ToString(), Shield.None => "Baseline", _ => shield.ToString()! }, Convert.ToHexString(commands), Convert.ToHexString(plans), Convert.ToHexString(marks),
            exams.ToArray(), falls, first, life.Agent.Programs(), life.Digest());
    }
}
