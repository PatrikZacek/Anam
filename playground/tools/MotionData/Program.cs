using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Anam.Playground.Motion.SixMoves;
using Feedback = Anam.Playground.Motion.Feedback;
using Joints = Anam.Playground.Motion.Joints;
using Signs = Anam.Playground.Motion.Signs;

// Regenerates the recorded examples of Motion Lab by running the training from the beginning.
// Usage: dotnet run --project playground/tools/MotionData -c Release -- [OUTPUT_DIR]
string output = args.Length > 0 ? args[0] : "playground/src/Anam.Playground.Wasm/wwwroot/motion/data";
Directory.CreateDirectory(output);
Parallel.ForEach(SixMovesSession.Starts, entry =>
{
    string start = entry.Value.Start;
    var stages = new List<StageImage>();
    Exam[] Life(Arm arm)
    {
        var agent = new Agent(arm, Trials.Birth(start));
        var exams = new List<Exam> { Trials.Test(agent, "birth") };
        for (int phase = 0, t = 0; phase < 3; phase++)
        {
            for (; t < Trials.Ends[phase]; t++)
            {
                int now = t;
                agent.Step(Draw.Below(start, "place", t, 2 * phase + 2), Trials.Fresh(start, t),
                    (a, there) => Trials.Noisy(there, Draw.Unit(start, a == 0 ? "noiseL" : "noiseR", now)));
            }
            exams.Add(Trials.Test(agent, "phase" + (phase + 1)));
            if (arm != Arm.A) continue;
            stages.Add(new(t, agent.Capture()));
            Console.WriteLine($"six {entry.Key} after {t}: {Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(agent.Image())))}");
        }
        return exams.ToArray();
    }
    var with = Life(Arm.A);
    var file = new StartFile("ANAM-040", "A", start, stages.ToArray(), with, Life(Arm.B));
    string json = JsonSerializer.Serialize(file);
    File.WriteAllText(Path.Combine(output, $"six-{entry.Key}.json"), json);
    Console.WriteLine($"six {entry.Key} file: {Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)))}");
});
Parallel.ForEach(Signs.SignsSession.Starts, entry =>
{
    string start = entry.Value.Start;
    var machines = new[] { Signs.Arm.A, Signs.Arm.G, Signs.Arm.C }.Select(arm =>
    {
        var life = new Signs.Life(start, arm);
        while (life.T < Signs.Life.Half) life.Step();
        Console.WriteLine($"signs {entry.Key} {arm}: {life.Digest()}");
        var (network, senses) = (life.Agent.Capture(), life.Senses?.Capture());
        var (first, swap) = (life.Test("first", 0), life.Test("swap", 1));
        while (life.T < Signs.Life.Half + Signs.Life.Early) life.Step();
        return new Signs.MachineImage(arm.ToString(), network, senses, first, swap, life.Test("early", 1));
    }).ToArray();
    File.WriteAllText(Path.Combine(output, $"signs-{entry.Key}.json"), JsonSerializer.Serialize(new Signs.SignsFile("ANAM-039", start, machines)));
});
// The shown trials start at the first one where both robots hit, both planners were told they missed, neither
// planner had a change under test, and the protected one had its full allowance.
Parallel.ForEach(Feedback.FeedbackSession.Starts, entry =>
{
    string start = entry.Value.Start;
    var shields = Feedback.FeedbackSession.Pair;
    Signs.Life Live(Signs.Shield s, int until) { var x = new Signs.Life(start, Signs.Arm.A, s); while (x.T < until) x.Step(); return x; }
    var (plain, guarded) = (Live(shields[0], 0), Live(shields[1], 0));
    int after = -1;
    while (after < 0)
    {
        bool idle = !plain.Agent.Pending(0) && !guarded.Agent.Pending(0);
        int[] left = [guarded.Agent.Allowance(0, 0), guarded.Agent.Allowance(0, 1)];
        var (x, y) = (plain.Step(), guarded.Step());
        if (idle && left[x.Cue] == 3 && (x.Marks & 3) == 1 && (y.Marks & 3) == 1) after = plain.T - 1;
    }
    var robots = shields.Select(s =>
    {
        var life = Live(s, after);
        var (network, senses) = (life.Agent.Capture(), life.Senses!.Capture());
        return new Feedback.RobotImage(s.ToString(), network, senses, Enumerable.Range(0, Feedback.FeedbackSession.Shown).Select(_ => life.Step().Marks).ToArray());
    }).ToArray();
    var exam = Live(shields[1], Signs.Life.Half).Test("first", 0);
    if (exam.Hits != 4) throw new InvalidDataException("This start had not solved both signs.");
    string json = JsonSerializer.Serialize(new Feedback.FeedbackFile("ANAM-039b", start, after, robots, exam.Commands));
    File.WriteAllText(Path.Combine(output, $"feedback-{entry.Key}.json"), json);
    Console.WriteLine($"feedback {entry.Key} after {after}: {Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(json)))}");
});
// One Reward, Two Joints starts from birth, so it needs no file. These lines are its table of fingerprints.
string[] prints = (from start in new[] { "01", "02" } from wiring in new[] { Joints.Wiring.A, Joints.Wiring.D, Joints.Wiring.F, Joints.Wiring.G } select (start, wiring)).AsParallel().AsOrdered().Select(x =>
{
    var life = new Joints.Life(Joints.JointsSession.PairSalt + x.start, x.wiring);
    string Until(int t) { while (life.T < t) life.Step(); return life.Digest(); }
    return $"        [(\"{x.start}\", Wiring.{x.wiring})] = [\"{Until(Joints.Life.Half)}\", \"{Until(2 * Joints.Life.Half)}\"],";
}).ToArray();
Console.WriteLine(string.Join('\n', prints));
