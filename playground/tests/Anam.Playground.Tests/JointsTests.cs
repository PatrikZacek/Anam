using System.Reflection;
using System.Text.Json;
using Anam.Playground;
using Anam.Playground.Motion.Joints;

/// <summary>Motion Lab, lesson 4: one joint, then two joints that share a single yes or no.</summary>
internal static class JointsTests
{
    static void Equal<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"{what}: expected {expected}, got {actual}");
    }
    static string Did(JointReport r) => $"{r.Event} {r.From}>{r.To} {(r.After.Testing == null ? "-" : r.After.Lead)}";
    static JointsPractice Practice(JointsSession s, int batch = 50)
    {
        while (true) { var p = s.Practice(batch); if (p.PartDone) return p; }
    }
    static void Refused(string code, Action run)
    {
        try { run(); } catch (PlaygroundRuleException e) when (e.Code == code) { return; }
        throw new Exception("expected " + code);
    }

    internal static void Run(Action<string, Action> test)
    {
        test("joints: the first four attempts of a single joint", () =>
        {
            var t = new JointsSession().Open().One;
            Equal("1:0D:140:False 1:BE:67:True 0:37:179:True 1:BE:67:True", string.Join(" ", t.Select(x => $"{x.Attempt.Cue}:{x.Attempt.Command[0]}:{x.Attempt.Sensor}:{x.Attempt.Hit}")), "attempts");
            Equal("try 0D>BE 0|count BE>BE 1|wait BE>BE 1|count BE>BE 0", string.Join("|", t.Select(x => Did(x.Joints[0]))), "what the joint did");
            Equal("True False", $"{t[3].Attempt.Hit} {t[3].Said}", "a real hit reported as a miss");
        });

        test("joints: two joints test, drop and keep the same pair together", () =>
        {
            var t = new JointsSession().Open().Two;
            Equal("1 2 10 11 12 13 14 15", string.Join(" ", t.Select(x => x.Attempt.Number)), "trials");
            Equal("7A C9,78 72,75 BA,8D B1,8D B1,7A C9,7A C9,8D B1", string.Join(",", t.Select(x => string.Join(" ", x.Attempt.Command))), "pairs");
            Equal("try 7A>78 0,restore 78>7A -,try 75>8D 0,count 8D>8D 1,count 8D>8D 2,wait 8D>8D 2,wait 8D>8D 2,accept 8D>8D -", string.Join(",", t.Select(x => Did(x.Joints[0]))), "shoulder");
            Equal("try C9>72 0,restore 72>C9 -,try BA>B1 0,count B1>B1 1,count B1>B1 2,wait B1>B1 2,wait B1>B1 2,accept B1>B1 -", string.Join(",", t.Select(x => Did(x.Joints[1]))), "elbow");
            Equal(true, t.All(x => x.Attempt.Hit == x.Attempt.Distance <= 8), "distance and hit agree");
        });

        test("joints: the visitor's report decides what both joints keep", () =>
        {
            var s = new JointsSession();
            var first = s.StartJudging();
            Equal("15 8D B1 True 2", $"{first.Number} {string.Join(" ", first.Command)} {first.Hit} {first.Joints[0].Lead}", "start");
            Equal(JsonSerializer.Serialize(first), JsonSerializer.Serialize((s.Next(1), s.Next(0)).Item2), "looking at the other target changes nothing");
            var yes = s.Report(true);
            Equal("True accept accept", $"{yes.True} {yes.Joints[0].Event} {yes.Joints[1].Event}", "a true yes");
            s.StartJudging();
            string events = "";
            for (int i = 0; i < 3; i++) { var a = s.Report(false); events += $"{a.True} {Did(a.Joints[0])} {Did(a.Joints[1])}|"; s.Next(0); }
            Equal("False count 8D>8D 1 count B1>B1 1|False count 8D>8D 0 count B1>B1 0|False restore 8D>75 - restore B1>BA -|", events, "three false noes throw a good pair away");
            Equal("75 BA False", $"{string.Join(" ", s.Next(0).Command)} {s.Next(0).Hit}", "the old pair is back");
        });

        test("joints: a report is about the attempt on show and runs nothing else", () =>
        {
            var s = new JointsSession();
            Agent Robot() => (Agent)typeof(JointsSession).GetField("judged", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(s)!;
            s.StartJudging();
            foreach (var (target, good) in new[] { (0, false), (1, true), (1, false), (0, true), (0, true), (0, true) })
            {
                var shown = s.Next(target);
                var control = Robot().Copy();
                control.Reward(good, good);
                var answer = s.Report(good);
                Equal(control.Image(), Robot().Image(), "only the report reached the machine");
                Equal(shown.Hit == good, answer.True, "truth of the shown attempt");
                Refused("not-ready", () => s.Report(good));
            }
        });

        test("joints: an exam names the place, also after the targets switched", () =>
        {
            var s = new JointsSession();
            s.StartPractice("01", "D");
            string Exams() => string.Join("|", Practice(s).Sides.Select(x => $"{x.Exam!.Left} {x.Exam.Right}"));
            Equal("True True|True False", Exams(), "first part");
            Equal("True True|True False", Exams(), "second part");
            Equal("(True, False) (False, True) (False, True) (True, False)", $"{JointsSession.Places([true, false], 0)} {JointsSession.Places([false, true], 0)} {JointsSession.Places([true, false], 1)} {JointsSession.Places([false, true], 1)}", "either place alone");
        });

        test("joints: practice repeats the recorded machines under every wiring", () =>
        {
            foreach (var (start, other, firstPart, secondPart, single) in new[]
            {
                ("01", "D", "TT/TF", "TT/FT", 1753), ("01", "F", "TT/FF", "TT/FF", 1405), ("01", "G", "TT/TF", "TT/FF", 0), ("02", "G", "TT/FT", "TT/FF", 0),
            })
            {
                var s = new JointsSession();
                s.StartPractice(start, other);
                static string Exams(JointsPractice p) => string.Join("/", p.Sides.Select(x => string.Concat(x.Exam!.Targets.Select(t => t ? 'T' : 'F'))));
                var a = Practice(s);
                Equal($"{firstPart} True", $"{Exams(a)} {a.Sides.All(x => x.Exam!.MatchesRecord)}", $"{start} {other} first part");
                var b = Practice(s);
                Equal($"{secondPart} True True", $"{Exams(b)} {b.Sides.All(x => x.Exam!.MatchesRecord)} {b.Finished}", $"{start} {other} second part");
                Equal($"0 {single}", string.Join(" ", b.Sides.Select(x => x.OnlyOneTesting)), $"{start} {other} trials with one joint testing");
            }
        });

        test("joints: the trace shows a muted, a scrambled and a stuck joint", () =>
        {
            var s = new JointsSession();
            PracticeTrace[] Trace(string other) { s.StartPractice("01", other); var p = s.Practice(0); while (p.Trial < 8) p = s.Practice(0); return p.Sides[1].Trace!; }
            Equal(true, Trace("D").All(t => t.Joints[1].Heard == null && t.Joints[1].Event == "deaf" && t.Joints[0].Heard != null), "muted elbow");
            Equal(true, Trace("G").Any(t => t.Joints[0].Event == "stuck" && t.Joints[0].To == t.Joints[0].Before.Bytes[t.Joints[0].Cue]), "a lost byte stays");
            Equal(true, Trace("F").All(t => t.Joints[1].Heard != null), "scrambled elbow still hears something");
        });

        test("joints: wrong requests are refused", () =>
        {
            var s = new JointsSession();
            Refused("not-ready", () => s.Report(true));
            Refused("not-ready", () => s.Practice(1));
            Refused("bad-request", () => s.StartPractice("01", "A"));
            Refused("bad-request", () => s.StartPractice("03", "D"));
            s.StartPractice("01", "D");
            s.StopPractice();
            Refused("not-ready", () => s.Practice(1));
        });
    }
}
