using System.Security.Cryptography;
using System.Text;

namespace Anam.Playground.Motion.SixMoves;

// Learning is off. Commands: M8-M11 for each of the six places. Source: two bits per place, which arms
// answered from memory. Known: bit per place, both hands really arrive.
internal sealed record Exam(string At, string Commands, int Source, int Known);
// Commands: M8-M11 per trial. Marks: one hex pair per trial, see Trial.
internal sealed record Row(string Start, string Variant, string Commands, string Marks,
    Exam[] Exams, int Falls, string First, string Last, string Image);

internal static class Trials
{
    internal const double Miss = .15, Luck = .05;
    // Ends of the three phases. Phase p practises places 1 to 2p + 2.
    internal static readonly int[] Ends = [3072, 9216, 18432];

    internal static bool Noisy(bool ok, double u) => ok ? u >= Miss : u < Luck;
    internal static byte[] Birth(string start) => Enumerable.Range(0, 24).Select(i => Draw.Byte(start, "birth", i)).ToArray();
    internal static byte[] Fresh(string start, int t) => Enumerable.Range(0, Joints.Units).Select(k => Draw.Byte(start, "fresh" + k, t)).ToArray();

    internal static Exam Test(Agent agent, string at)
    {
        var all = new List<byte>();
        int source = 0, known = 0;
        for (int g = 0; g < Body.Places; g++)
        {
            var (c, s) = agent.Answer(g);
            all.AddRange(c);
            source |= s << 2 * g;
            if (Body.Hit(Body.Play(new(c[0], c[1], c[2], c[3])).Hands, g)) known |= 1 << g;
        }
        return new(at, Convert.ToHexString(all.ToArray()), source, known);
    }

    internal static Row Run(string start, Arm arm, bool restore, int length = 18432)
    {
        var agent = new Agent(arm, Birth(start));
        string first = agent.Programs();
        var exams = new List<Exam> { Test(agent, "birth") };
        byte[] commands = new byte[length * 4], marks = new byte[length];
        int falls = 0, phase = 0;
        for (int t = 0; t < length; t++)
        {
            if (t == Ends[phase]) exams.Add(Test(agent, "phase" + ++phase));
            // The replay process continues from serialized snapshots.
            if (restore && t % 256 == 101) agent = agent.Copy();
            int now = t;
            var trial = agent.Step(Draw.Below(start, "place", t, 2 * phase + 2), Fresh(start, t),
                (a, there) => Noisy(there, Draw.Unit(start, a == 0 ? "noiseL" : "noiseR", now)));
            trial.Command.CopyTo(commands, 4 * t);
            marks[t] = trial.Marks;
            if (trial.Fell) falls++;
        }
        exams.Add(Test(agent, "phase" + (phase + 1)));
        return new(start, arm.ToString(), Convert.ToHexString(commands), Convert.ToHexString(marks), exams.ToArray(), falls,
            first, agent.Programs(), Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(agent.Image()))));
    }
}
