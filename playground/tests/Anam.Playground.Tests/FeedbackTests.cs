using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Anam.Playground;
using Anam.Playground.Motion.Feedback;
using Anam.Playground.Motion.Signs;

/// <summary>Motion Lab, lesson 3: what one negative report does to a planner, with and without protection.</summary>
internal static class FeedbackTests
{
    static void Equal<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"{what}: expected {expected}, got {actual}");
    }
    static string Data(string id, [CallerFilePath] string here = "") => File.ReadAllText(
        Path.Combine(Path.GetDirectoryName(here)!, "../../src/Anam.Playground.Wasm/wwwroot/motion/data", $"feedback-{id}.json"));
    static (FeedbackSession Session, FeedbackStart Start) Open(string id) { var s = new FeedbackSession(); return (s, s.Open(id, Data(id))); }
    static string Line(FeedbackRobot r) => $"{r.Attempt.PlannerByte} plan {r.Attempt.Plan} {(r.Attempt.Hit ? "hit" : "miss")}, heard {r.Heard.Planner} {r.Heard.Left} {r.Heard.Right}, {r.Reaction.Event} {r.Reaction.From}>{r.Reaction.To}";

    internal static void Run(Action<string, Action> test)
    {
        test("feedback: trials 476 to 478 of start 01, robot by robot", () =>
        {
            var t = Open("01").Start.Trials;
            Equal("476 477 478", string.Join(" ", t.Select(x => x.Number)), "numbers");
            Equal("18 plan 0 hit, heard False True True, try 18>81", Line(t[0].Robots[0]), "476, no protection");
            Equal("81 plan 1 miss, heard False True False, restore 81>18", Line(t[1].Robots[0]), "477, no protection");
            Equal("18 plan 0 hit, heard True True True, keep 18>18", Line(t[2].Robots[0]), "478, no protection");
            Equal("92 plan 0 hit, heard False True True, tolerate 92>92", Line(t[0].Robots[1]), "476, protected");
            Equal("92 plan 0 hit, heard True False True, keep 92>92", Line(t[1].Robots[1]), "477, protected");
            Equal("92 plan 0 hit, heard True True True, keep 92>92", Line(t[2].Robots[1]), "478, protected");
            Equal("3 2 3", string.Join(" ", t[0].Robots[1].Attempt.Planner.Allowance![0], t[0].Robots[1].Reaction.Planner.Allowance![0], t[1].Robots[1].Reaction.Planner.Allowance![0]), "allowance");
        });

        test("feedback: start 02 is chosen by the same rule", () =>
        {
            var t = Open("02").Start.Trials[0];
            Equal("195 True True False False", $"{t.Number} {t.Robots[0].Attempt.Hit} {t.Robots[1].Attempt.Hit} {t.Robots[0].Heard.Planner} {t.Robots[1].Heard.Planner}", "first trial");
            Equal("try tolerate", $"{t.Robots[0].Reaction.Event} {t.Robots[1].Reaction.Event}", "reactions");
        });

        test("feedback: three false misses are tolerated, the fourth starts a change, a success refills", () =>
        {
            var s = Open("01").Session;
            var first = s.StartVerdicts();
            Equal(first.Robots[0].PlannerByte + first.Robots[0].Command, first.Robots[1].PlannerByte + first.Robots[1].Command, "same beginning");
            Equal("3 0", string.Join(" ", first.Robots[1].Planner.Allowance!), "Moon was confirmed, Sun was not");
            string plain = "", guarded = "";
            for (int i = 0; i < 5; i++)
            {
                var a = s.Report(false);
                plain += a.Reactions[0].Event + " ";
                guarded += a.Reactions[1].Event + a.Reactions[1].Planner.Allowance![0] + " ";
                s.Next(0, false);
            }
            Equal("try restore try restore try ", plain, "no protection");
            Equal("tolerate2 tolerate1 tolerate0 try0 restore0 ", guarded, "protected");
            Equal("keep 3", $"{s.Report(true).Reactions[1].Event} {s.Next(0, false).Robots[1].Planner.Allowance![0]}", "a success refills the allowance");
        });

        test("feedback: a sign that never succeeded gets no allowance, and the other sign does not count", () =>
        {
            var s = Open("01").Session;
            s.StartVerdicts();
            s.Next(1, false);
            Equal("try try", string.Join(" ", s.Report(false).Reactions.Select(r => r.Event)), "first report about Sun");
            s.Next(0, false);
            var wait = s.Report(true);
            Equal("wait wait", string.Join(" ", wait.Reactions.Select(r => r.Event)), "Moon while Sun is under test");
            Equal(3, wait.Reactions[1].Planner.Allowance![0], "Moon keeps its allowance");
            string events = "";
            foreach (bool good in new[] { true, false, true, true, true }) { s.Next(1, false); events += s.Report(good).Reactions[1].Event + " "; }
            Equal("count count count count accept ", events, "a net lead of three is needed");
            Equal(3, s.Next(1, false).Robots[1].Planner.Allowance![1], "an accepted byte starts with a full allowance");
        });

        test("feedback: a new byte may pick the same plan, and the joints never change", () =>
        {
            var s = Open("01").Session;
            var before = s.StartVerdicts().Robots[0];
            s.Report(false);
            var after = s.Next(0, false).Robots[0];
            Equal("9C 0 True", $"{after.PlannerByte} {after.Plan} {after.Hit}", "first random byte");
            Equal(before.Command, after.Command, "same commands for the same plan");
            Equal(false, s.Next(0, true).Robots[0].Hit, "the switched rule changes the score");
            Equal("True", $"{s.Report(false).True[1]}", "now a reported miss is true");
        });

        test("feedback: repeating an attempt without a report changes nothing", () =>
        {
            var s = Open("01").Session;
            string a = JsonSerializer.Serialize(s.StartVerdicts());
            s.Next(1, true); s.Next(1, false);
            Equal(a, JsonSerializer.Serialize(s.Next(0, false)), "same attempt again");
            s.Report(false);
            Equal(a, JsonSerializer.Serialize(s.StartVerdicts()), "reset");
        });

        test("feedback: a report is about the attempt on show and runs nothing else", () =>
        {
            var s = Open("01").Session;
            Agent[] Robots() => (Agent[])typeof(FeedbackSession).GetField("judged", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(s)!;
            var shown = s.StartVerdicts();
            foreach (var (cue, rule, good) in new[] { (0, false, false), (0, true, false), (1, true, true), (1, false, false), (0, false, true) })
            {
                shown = s.Next(cue, rule);
                var control = Robots().Select((a, i) => Agent.Restore(a.Capture(), FeedbackSession.Pair[i])).ToArray();
                foreach (var a in control) a.TellPlanner(good);
                var answer = s.Report(good);
                Equal(string.Join("|", control.Select(a => a.Image())), string.Join("|", Robots().Select(a => a.Image())), "only the report reached the machines");
                Equal(string.Join(" ", shown.Robots.Select(r => r.Hit == good)), string.Join(" ", answer.True), "truth of the shown attempt");
                try { s.Report(good); } catch (PlaygroundRuleException e) when (e.Code == "not-ready") { continue; }
                throw new Exception("one attempt took two reports");
            }
            s.StartVerdicts();
            Equal("try", s.Report(false).Reactions[0].Event, "a reset brings a new attempt");
        });

        test("feedback: start 02 switches from Cross to Open after a true miss", () =>
        {
            var s = Open("02").Session;
            s.StartVerdicts();
            var before = s.Next(0, true).Robots;
            Equal("True True", string.Join(" ", s.Report(false).True), "both really missed");
            var after = s.Next(0, true).Robots;
            Equal("0E 0 False > 0D 1 True", $"{before[0].PlannerByte} {before[0].Plan} {before[0].Hit} > {after[0].PlannerByte} {after[0].Plan} {after[0].Hit}", "quick robot");
            Equal("0E 0 False", $"{after[1].PlannerByte} {after[1].Plan} {after[1].Hit}", "careful robot");
        });

        test("feedback: only the covered neurons tolerate a miss", () =>
        {
            foreach (var shield in Enum.GetValues<Shield>())
            {
                var a = Agent.Create([0, 1, 2, 3, 4, 5, 6, 7, 8, 9], shield);
                foreach (bool good in new[] { true, false })
                {
                    a.Random([20, 21, 22, 23, 24]); a.Plan(0); a.Act(0); a.Feedback(good, good, good);
                }
                Equal(shield is Shield.None or Shield.Arms, a.Pending(0), shield + " planner");
                Equal(shield is Shield.None or Shield.Planner, a.Pending(3), shield + " joint");
            }
        });

        test("feedback: a damaged example is refused and the open one stays usable", () =>
        {
            var (s, _) = Open("01");
            string json = Data("01");
            foreach (string bad in new[] { "{", Data("02"), json.Replace("\"After\":475", "\"After\":476") })
            {
                try { s.Open("01", bad); } catch (PlaygroundRuleException e) when (e.Code == "damaged") { continue; }
                throw new Exception("damaged data was accepted");
            }
            Equal(true, s.StartVerdicts().Robots[0].Hit, "still usable");
            var file = JsonSerializer.Deserialize<FeedbackFile>(json)!;
            file.Robots[1].Marks[1] ^= 1;
            try { FeedbackSession.Replay(file); } catch (InvalidDataException) { return; }
            throw new Exception("a changed record was accepted");
        });
    }
}
