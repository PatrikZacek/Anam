using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Anam.Playground.Motion.SixMoves;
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
