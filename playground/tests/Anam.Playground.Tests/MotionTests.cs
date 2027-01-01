using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Anam.Playground;
using Anam.Playground.Motion.SixMoves;

/// <summary>Motion Lab, lesson 1: recorded ANAM-040 machines, the bypass and the live training.</summary>
internal static class MotionTests
{
    static void Equal<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"{what}: expected {expected}, got {actual}");
    }
    static void Damaged(string json, string what)
    {
        try { new SixMovesSession().Open("01", json); }
        catch (PlaygroundRuleException e) when (e.Code == "damaged") { return; }
        throw new Exception(what + " was accepted");
    }
    static string Data(string id, [CallerFilePath] string here = "") => File.ReadAllText(
        Path.Combine(Path.GetDirectoryName(here)!, "../../src/Anam.Playground.Wasm/wwwroot/motion/data", $"six-{id}.json"));
    static (SixMovesSession Session, SixStart Start) Open(string id) { var s = new SixMovesSession(); return (s, s.Open(id, Data(id))); }
    static string At(SixHand h) => $"{h.Landed.X},{h.Landed.Y}";
    static string Digest(Agent a) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(a.Image())));
    static void Step(Agent a, string start, int t, int phase) => a.Step(Draw.Below(start, "place", t, 2 * phase + 2), Trials.Fresh(start, t),
        (arm, there) => Trials.Noisy(there, Draw.Unit(start, arm == 0 ? "noiseL" : "noiseR", t)));

    internal static void Run(Action<string, Action> test)
    {
        test("motion: move 1 comes from memory, the bypass gives move 5, and memory brings move 1 back", () =>
        {
            var (s, start) = Open("01");
            var with = s.Probe(3, 0, false);
            Equal("744383D0", with.Command, "normal command");
            Equal("True True True memory memory", $"{with.Hit} {with.Left.Hit} {with.Right.Hit} {with.Left.Source} {with.Right.Source}", "normal answer");
            Equal("14,18 -15,19", $"{At(with.Left)} {At(with.Right)}", "normal landing");
            Equal("19,23 -19,23", $"{with.Left.Target.X},{with.Left.Target.Y} {with.Right.Target.X},{with.Right.Target.Y}", "targets");
            var without = s.Probe(3, 0, true);
            Equal("75C0864A", without.Command, "bypassed command");
            Equal("-17,14 17,15", $"{At(without.Left)} {At(without.Right)}", "bypassed landing");
            Equal("False 4 joints joints", $"{without.Hit} {without.LooksLikeMove} {without.Left.Source} {without.Right.Source}", "bypassed answer");
            Equal(JsonSerializer.Serialize(with), JsonSerializer.Serialize(s.Probe(3, 0, false)), "recall after the bypass");
            Equal(21, with.Frames.Length, "recorded poses");
            Equal("2 1 0", string.Join(" ", start.KnownWithoutMemory.Skip(1)), "moves known without memory");
        });

        test("motion: all six moves with and without memory, in any order, never touch the recorded machine", () =>
        {
            foreach (var (id, hits) in new[] { ("01", "4 5"), ("08", "4") })
            {
                var (s, _) = Open(id);
                var ask = Enumerable.Range(0, 12).Select(i => (Move: i % 6, Bypass: i > 5)).ToArray();
                string Ask((int Move, bool Bypass) q) => JsonSerializer.Serialize(s.Probe(3, q.Move, q.Bypass));
                var forward = ask.Select(Ask).ToArray();
                Equal(true, forward.Reverse().SequenceEqual(ask.Reverse().Select(Ask)), "order of requests, start " + id);
                var probes = ask.Select(q => s.Probe(3, q.Move, q.Bypass)).ToArray();
                Equal(true, probes.All(p => p.StateUnchanged), "state");
                Equal(true, probes.Take(6).All(p => p.Hit && p.Left.Source == "memory" && p.Right.Source == "memory"), "recall, start " + id);
                Equal(hits, string.Join(" ", probes.Skip(6).Where(p => p.Hit).Select(p => p.Move)), "bypass, start " + id);
                Equal(2, probes.Skip(6).Select(p => p.Command).Distinct().Count(), "six requests, two sets of joint commands");
            }
        });

        test("motion: the joints' two positions are reused while the answer for move 1 stays", () =>
        {
            var (_, start) = Open("01");
            Equal("67D2F254 744383D0 C4D42158 75C0864A", string.Join(" ", start.Stages.Select(x => string.Concat(x.Joints.Select(j => j.Odd)))), "moves 1, 3, 5");
            Equal("DB77FE52 40A7D748 93916B74 BD97692C", string.Join(" ", start.Stages.Select(x => string.Concat(x.Joints.Select(j => j.Even)))), "moves 2, 4, 6");
            Equal("67D2F254 744383D0 744383D0 744383D0", string.Join(" ", start.Stages.Select(x => x.Answers[0])), "answer for move 1");
            Equal("0 2 4 6", string.Join(" ", start.Stages.Select(x => x.Known.Take(x.Practiced).Count(k => k))), "practiced moves known");
        });

        test("motion: equal bytes can come from different sources, and one arm can be recalled alone", () =>
        {
            var (s, _) = Open("01");
            var (with, without) = (s.Probe(1, 0, false), s.Probe(1, 0, true));
            Equal(with.Command, without.Command, "same bytes after the first phase");
            Equal("memory joints", $"{with.Left.Source} {without.Left.Source}", "different sources");
            var (other, start) = Open("08");
            var partial = other.Probe(2, 3, false);
            Equal("memory joints False", $"{partial.Left.Source} {partial.Right.Source} {partial.Hit}", "move 4 of start 08 after phase 2");
            Equal(3, start.Stages[2].Known.Count(k => k), "start 08 knows three of four");
        });

        test("motion: a memory needs two agreeing successes, keeps a zero command and gives up at the eighth miss", () =>
        {
            var m = new Anam.Playground.Motion.SixMoves.Patient.Cerebellum(7, 7);
            byte? Ask(byte seen) { var r = m.Open(2, 100); m.Issue(r ?? 0); m.Complete(seen); return r; }
            Equal(null, Ask(100), "first"); Equal(null, Ask(100), "second");
            for (int i = 0; i < 8; i++) Equal((byte?)0, Ask(200), $"zero command before miss {i + 1}");
            Equal(null, Ask(100), "after eight misses");
        });

        test("motion: a change still under test does not count as a stored command", () =>
        {
            var agent = new Agent(Arm.A, new byte[24]);
            agent.Step(0, [9, 9, 9, 9], (_, there) => there);
            Equal(true, Enumerable.Range(0, 4).All(agent.Group(0).Pending), "all joints test a change");
            Equal("00000000", Convert.ToHexString(agent.JointAnswer(0)), "stored commands");
            string before = Digest(agent);
            agent.Answer(0);
            Equal(before, Digest(agent), "an answer leaves the machine alone");
        });

        test("motion: a restored machine continues exactly like one that never stopped", () =>
        {
            var file = JsonSerializer.Deserialize<StartFile>(Data("01"))!;
            var whole = new Agent(Arm.A, Trials.Birth(file.Start));
            for (int t = 0; t < 3072; t++) Step(whole, file.Start, t, 0);
            var resumed = Agent.Restore(Arm.A, file.Stages[0].Image);
            for (int t = 3072; t < 3584; t++) { Step(whole, file.Start, t, 1); Step(resumed, file.Start, t, 1); }
            Equal(Digest(whole), Digest(resumed), "machine after 512 more trials");
        });

        test("motion: live training repeats the recorded exams with and without memory", () =>
        {
            var (s, _) = Open("08");
            var p = s.StartTraining();
            while (!p.PhaseDone) p = s.Train(200);
            Equal("3072 2 2 True True", $"{p.Trial} {p.WithMemory.Known} {p.WithoutMemory.Known} {p.WithMemory.MatchesRecord} {p.WithoutMemory.MatchesRecord}", "first phase");
            p = s.Train(0);
            Equal("3073 4 False", $"{p.Trial} {p.Of} {p.PhaseDone}", "second phase begins");
            s.StopTraining();
            try { s.Train(1); } catch (PlaygroundRuleException e) when (e.Code == "no-training") { return; }
            throw new Exception("stopped training continued");
        });

        test("motion: an edited comparison is refused and the open start stays usable", () =>
        {
            foreach (string id in new[] { "01", "08" })
            {
                var (s, _) = Open(id);
                string json = Data(id), answer = JsonSerializer.Serialize(s.Probe(3, 0, false));
                s.StartTraining();
                s.Train(0);
                StartFile Copy() => JsonSerializer.Deserialize<StartFile>(json)!;
                var (known, missing) = (Copy(), Copy());
                known.WithoutMemory[3] = known.WithoutMemory[3] with { Known = 63 };
                missing.WithoutMemory[2] = null!;
                foreach (var bad in new[] { known, missing })
                {
                    try { s.Open(id, JsonSerializer.Serialize(bad)); }
                    catch (PlaygroundRuleException e) when (e.Code == "damaged") { continue; }
                    throw new Exception("an edited comparison was accepted, start " + id);
                }
                Equal(answer, JsonSerializer.Serialize(s.Probe(3, 0, false)), "the open start still answers");
                Equal(2, s.Train(0).Trial, "its training goes on");
            }
        });

        test("motion: a damaged example is refused", () =>
        {
            string json = Data("01");
            Damaged("{", "broken JSON");
            Damaged(Data("08"), "another start");
            int ram = json.IndexOf("\"Ram\":\"", StringComparison.Ordinal) + 60;
            Damaged(json[..ram] + (json[ram] == 'A' ? 'B' : 'A') + json[(ram + 1)..], "changed memory");
            Damaged(json.Replace("\"Known\":63", "\"Known\":62"), "changed exam");
        });
    }
}
