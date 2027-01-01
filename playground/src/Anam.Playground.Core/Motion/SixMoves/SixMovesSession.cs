using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Anam.Playground.Motion.SixMoves;

internal sealed record StageImage(int Trials, AgentImage Image);
// What the lesson loads for one recorded start: three resumable machines and the exams of two conditions.
// The machine before practice needs no image, it is built from the start's birth bytes.
internal sealed record StartFile(string Study, string Variant, string Start, StageImage[] Stages, Exam[] WithMemory, Exam[] WithoutMemory);

public sealed record SixPoint(int X, int Y);
public sealed record SixHand(SixPoint Landed, SixPoint Target, bool Hit, string Source, string Command);
/// <summary>One no-feedback request put to a copy of a recorded machine.</summary>
public sealed record SixProbe(int Stage, int Trials, int Move, bool Bypassed, string Command, SixHand Left, SixHand Right,
    bool Hit, int? LooksLikeMove, double[][] Frames, bool StateUnchanged);
public sealed record SixJoint(string Name, string Odd, string Even, bool Testing);
public sealed record SixStage(int Stage, int Trials, int Practiced, SixJoint[] Joints, bool[] Known, string[] Answers, int[] Sources);
public sealed record SixStart(string Id, SixStage[] Stages, int[] KnownWithoutMemory, SixPoint[][] Targets);
public sealed record SixSide(int Hits, int Window, double[] Blocks, int? Known, bool? MatchesRecord);
public sealed record SixTraining(int Trial, int Phase, int PhaseStart, int PhaseEnd, bool PhaseDone, bool Finished, int Move,
    SixSide WithMemory, SixSide WithoutMemory, int Of);

/// <summary>
/// Six Moves, Two Slots: questions put to recorded ANAM-040 machines, and the same training run live.
/// A probe never reaches the recorded machine. It gives no feedback and draws nothing.
/// </summary>
public sealed class SixMovesSession
{
    static readonly string[] JointNames = ["left shoulder", "left elbow", "right shoulder", "right elbow"];
    static readonly string[] At = ["birth", "phase1", "phase2", "phase3"];

    // The recorded starts this lesson can open, with the SHA-256 of the whole file and of each machine after
    // 3,072, 9,216 and 18,432 trials. The file digest also covers the exams of the machine trained without memory.
    // The last machine digest of each start is the one the study itself stored.
    internal static readonly Dictionary<string, (string Start, string File, string[] Images)> Starts = new()
    {
        ["01"] = ("BB917B9E1C2F7A314996CBA73959D869-01", "1C38AFF7C8074E566FB64A3AC156D49108566F0582FD7E4FED6CF6454B93CD81", [
            "4C0AACF679D7A9BAB581234CEE2509CA3A3931406FAD250CB3178AFAD7180514",
            "67A12DC58065BC0456643B1275B138CC00016429BC67EF11C5DACFCDC1A9B219",
            "95F30CAE7EAB30B1641FC3B602448DC0EB7A874694B02C80FAE8742E0CB078DA"]),
        ["08"] = ("BB917B9E1C2F7A314996CBA73959D869-08", "6E62A9D51C0155269ECC55EC4E50490DB973B5E04AF8334A323F51858E2E1587", [
            "6571F609BE9C513E6E28083A9296C6AA6236BECB982378ED669133A01692B222",
            "69CDBC185338BD9F2F49DD3C2B7E312FC8288AE912F80080926980CF04920A51",
            "C87A7E6657EF8702D792C7CF6CDBB61A2B908CB9090CEEBF62059D95A85A263E"]),
    };

    sealed class Opened(string id, StartFile file, Agent[] agents)
    {
        internal string Id => id;
        internal StartFile File => file;
        internal Agent[] Agents => agents;
        internal string[] Digests { get; } = agents.Select(Digest).ToArray();
    }
    Opened? opened;
    Training? training;

    static string Digest(Agent a) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(a.Image())));
    Opened Need() => opened ?? throw new PlaygroundRuleException("no-start", "Load a recorded start first.");
    static int Bits(int v) => System.Numerics.BitOperations.PopCount((uint)v);
    static SixPoint Point((byte X, byte Y) p) => new(p.X - 128, p.Y);

    /// <summary>Opens a start and refuses it unless the file and every machine have the expected digest and every machine repeats its recorded exam. A start that is already open then stays open.</summary>
    public SixStart Open(string id, string json)
    {
        if (!Starts.TryGetValue(id, out var expected)) throw new PlaygroundRuleException("unknown-start", "This lesson has no such start.");
        Opened start;
        SixStart view;
        try
        {
            if (Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json))) != expected.File) throw new InvalidDataException();
            var file = JsonSerializer.Deserialize<StartFile>(json) ?? throw new InvalidDataException();
            if (file is not { Study: "ANAM-040", Variant: "A", Stages.Length: 3, WithMemory.Length: 4, WithoutMemory.Length: 4 } ||
                file.Start != expected.Start || !file.Stages.Select(s => s.Trials).SequenceEqual(Trials.Ends)) throw new InvalidDataException();
            Agent[] agents = [new Agent(Arm.A, Trials.Birth(file.Start)), .. file.Stages.Select(s => Agent.Restore(Arm.A, s.Image))];
            start = new(id, file, agents);
            if (!start.Digests.Skip(1).SequenceEqual(expected.Images) ||
                !Enumerable.Range(0, 4).All(i => Trials.Test(agents[i], At[i]) == file.WithMemory[i])) throw new InvalidDataException();
            view = new(id, Enumerable.Range(0, 4).Select(i => View(start, i)).ToArray(),
                file.WithoutMemory.Select((e, i) => Bits(e.Known & (1 << 2 * i) - 1)).ToArray(),
                Body.Goals.Select(g => new[] { Point(g.Arm(0)), Point(g.Arm(1)) }).ToArray());
        }
        catch (Exception e) when (e is not PlaygroundRuleException)
        {
            throw new PlaygroundRuleException("damaged", "The recorded example does not match its fingerprint, so it is not shown.");
        }
        (opened, training) = (start, null);
        return view;
    }

    static SixStage View(Opened s, int stage)
    {
        var agent = s.Agents[stage];
        var exam = s.File.WithMemory[stage];
        byte[] stored = agent.Group(0).Accepted();
        return new(stage, stage == 0 ? 0 : Trials.Ends[stage - 1], 2 * stage,
            Enumerable.Range(0, 4).Select(k => new SixJoint(JointNames[k], stored[2 * k].ToString("X2"), stored[2 * k + 1].ToString("X2"), agent.Group(0).Pending(k))).ToArray(),
            Enumerable.Range(0, 6).Select(g => (exam.Known >> g & 1) == 1).ToArray(),
            Enumerable.Range(0, 6).Select(g => exam.Commands.Substring(8 * g, 8)).ToArray(),
            Enumerable.Range(0, 6).Select(g => exam.Source >> 2 * g & 3).ToArray());
    }

    /// <summary>Asks for a move with learning off. The bypass skips both arms' memory proposals and nothing else.</summary>
    public SixProbe Probe(int stage, int move, bool bypass)
    {
        var s = Need();
        if (stage is < 0 or > 3 || move is < 0 or >= Body.Places) throw new PlaygroundRuleException("bad-request", "There is no such move.");
        var agent = s.Agents[stage];
        var (c, source) = bypass ? (agent.JointAnswer(move), 0) : agent.Answer(move);
        var ride = Body.Ride(new(c[0], c[1], c[2], c[3]));
        SixHand Hand(int a) => new(Point(ride.Hands.Arm(a)), Point(Body.Goals[move].Arm(a)), Body.At(ride.Hands.Arm(a), a, move),
            (source >> a & 1) == 1 ? "memory" : "joints", Convert.ToHexString(c, 2 * a, 2));
        var match = Enumerable.Range(0, Body.Places).Where(g => Body.Hit(ride.Hands, g)).Select(g => (int?)g).FirstOrDefault();
        return new(stage, stage == 0 ? 0 : Trials.Ends[stage - 1], move, bypass, Convert.ToHexString(c), Hand(0), Hand(1),
            Body.Hit(ride.Hands, move), match, ride.Frames, Digest(agent) == s.Digests[stage]);
    }

    // ── Live training from the birth bytes, with the recorded schedule, for two machines at once ──

    sealed class Side(Arm arm, string start)
    {
        internal readonly Agent Agent = new(arm, Trials.Birth(start));
        internal readonly byte[] Hit = new byte[Trials.Ends[^1]];
        internal int? Known;
        internal bool? Matches;
        internal void Step(string start, int t, int move)
        {
            var trial = Agent.Step(move, Trials.Fresh(start, t), (a, there) => Trials.Noisy(there, Draw.Unit(start, a == 0 ? "noiseL" : "noiseR", t)));
            Hit[t] = (byte)(trial.Marks & 1);
        }
        internal void Exam(int phase, Exam recorded)
        {
            var e = Trials.Test(Agent, At[phase]);
            (Known, Matches) = (Bits(e.Known & (1 << 2 * phase) - 1), e == recorded);
        }
        internal SixSide View(int t)
        {
            int window = Math.Min(t, 384);
            return new(Hit.AsSpan(t - window, window).ToArray().Sum(b => b), window,
                Enumerable.Range(0, t / 384).Select(i => Math.Round(Hit.Skip(384 * i).Take(384).Average(b => 100.0 * b), 1)).ToArray(), Known, Matches);
        }
    }
    sealed class Training(string start)
    {
        internal readonly string Start = start;
        internal readonly Side A = new(Arm.A, start), B = new(Arm.B, start);
        internal int T, Phase, Move;
        internal bool Done;
    }

    public SixTraining StartTraining()
    {
        training = new(Need().File.Start);
        return Progress();
    }

    /// <summary>Runs whole trials for about the given time. Stops at the end of a phase, where both machines take the exam.</summary>
    public SixTraining Train(int milliseconds)
    {
        var s = Need();
        var run = training ?? throw new PlaygroundRuleException("no-training", "Start the training first.");
        if (run.T == Trials.Ends[^1]) return Progress();
        if (run.Done) { run.Phase++; run.Done = false; run.A.Known = run.B.Known = null; run.A.Matches = run.B.Matches = null; }
        var clock = System.Diagnostics.Stopwatch.StartNew();
        do
        {
            run.Move = Draw.Below(run.Start, "place", run.T, 2 * run.Phase + 2);
            run.A.Step(run.Start, run.T, run.Move);
            run.B.Step(run.Start, run.T, run.Move);
            run.T++;
        }
        while (run.T < Trials.Ends[run.Phase] && clock.ElapsedMilliseconds < milliseconds);
        if (run.T == Trials.Ends[run.Phase])
        {
            run.Done = true;
            run.A.Exam(run.Phase + 1, s.File.WithMemory[run.Phase + 1]);
            run.B.Exam(run.Phase + 1, s.File.WithoutMemory[run.Phase + 1]);
        }
        return Progress();
    }

    public void StopTraining() => training = null;

    SixTraining Progress()
    {
        var r = training!;
        return new(r.T, r.Phase, r.Phase == 0 ? 0 : Trials.Ends[r.Phase - 1], Trials.Ends[r.Phase], r.Done, r.T == Trials.Ends[^1], r.Move,
            r.A.View(r.T), r.B.View(r.T), 2 * r.Phase + 2);
    }
}
