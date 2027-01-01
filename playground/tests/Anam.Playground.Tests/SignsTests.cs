using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Anam.Playground;
using Anam.Playground.Motion.Signs;

/// <summary>Motion Lab, lesson 2: recorded ANAM-039 machines around the rule change.</summary>
internal static class SignsTests
{
    static void Equal<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"{what}: expected {expected}, got {actual}");
    }
    static string Data(string id, [CallerFilePath] string here = "") => File.ReadAllText(
        Path.Combine(Path.GetDirectoryName(here)!, "../../src/Anam.Playground.Wasm/wwwroot/motion/data", $"signs-{id}.json"));
    static (SignsSession Session, SignsStart Start) Open(string id) { var s = new SignsSession(); return (s, s.Open(id, Data(id))); }
    static SignsPractice Practice(SignsSession s, int batch = 50)
    {
        s.StartPractice();
        while (true) { var p = s.Practice(batch); if (p.Finished) return p; }
    }

    internal static void Run(Action<string, Action> test)
    {
        test("signs: switching the rule breaks both tasks and no movement", () =>
        {
            var (s, start) = Open("01");
            Equal("E6 DF", string.Join(" ", start.Before.Planner), "planner bytes");
            Equal("75435FA285C0C764", string.Concat(start.Before.Joints), "joint bytes");
            for (int cue = 0; cue < 2; cue++)
            {
                var (a, b) = (s.Ask(cue, false, false), s.Ask(cue, true, false));
                Equal($"{cue} True", $"{a.Plan} {a.Hit}", "before the switch");
                Equal(false, b.Hit, "after the switch");
                Equal(true, b.Left.FollowedPlan && b.Right.FollowedPlan && b.StateUnchanged, "both hands followed the plan");
                Equal(a.Command + a.PlannerByte + JsonSerializer.Serialize(a.Frames), b.Command + b.PlannerByte + JsonSerializer.Serialize(b.Frames), "same motion under both rules");
                var direct = s.Direct(cue, false);
                Equal("True True  ", $"{direct.Left.FollowedPlan} {direct.Right.FollowedPlan} {direct.Cue} {direct.Hit}", "movement without the planner");
            }
        });

        test("signs: 128 trials change the plan choice and leave the movements of start 01 alone", () =>
        {
            var (s, _) = Open("01");
            var p = Practice(s);
            Equal("A 2 0 2 4 0 True|G 2 0 1 3 6 True|C 0 0 0 0 0 True", string.Join("|", p.Results!.Select(r =>
                $"{r.Variant} {r.SolvedBefore} {r.SolvedSwapped} {r.SolvedAfter} {r.MovementsAfter} {r.JointBytesChanged} {r.MatchesRecord}")), "three machines");
            Equal("A9 C6", string.Join(" ", p.Results![0].After.Planner), "new planner bytes");
            Equal(2, p.Results[0].HitsWithTestsActive, "hits with untested changes left in");
            Equal("True True", $"{s.Ask(0, true, true).Hit} {s.Ask(1, true, true).Hit}", "both signs after practice");
            Equal("False", $"{s.Ask(0, true, false).Hit}", "the recorded robot itself is unchanged");
            Equal(JsonSerializer.Serialize(p), JsonSerializer.Serialize(Practice(s, 0)), "practice again, in smaller batches");
        });

        test("signs: start 02 solves both signs again with different joint bytes", () =>
        {
            var (s, _) = Open("02");
            var a = Practice(s).Results![0];
            Equal("2 4 True True", $"{a.SolvedAfter} {a.MovementsAfter} {a.JointBytesChanged > 0} {a.MatchesRecord}", "start 02");
        });

        test("signs: the log of a trial follows the planner's own rule", () =>
        {
            var trials = Practice(Open("01").Session).Trials!;
            Equal(128, trials.Length, "trials");
            Equal(true, trials.Any(t => !t.Reward && t.LeftSignal && t.RightSignal && t.Event == "try"), "a trial where the reward and both arm signals disagree");
            int open = -1, lead = 0;
            foreach (var t in trials)
            {
                Equal(Convert.ToInt32(t.PlannerByte, 16) & 1, t.Plan, "lowest bit is the plan");
                if (open < 0 && trials[0] == t && t.Event is "count" or "wait" or "accept" or "restore") { open = t.Event == "wait" ? 1 - t.Cue : t.Cue; lead = t.Event == "count" ? t.Lead : 0; if (t.Event is "accept" or "restore") open = -1; continue; }
                string expected = open < 0 ? t.Reward ? "keep" : "try" : open != t.Cue ? "wait" : (lead += t.Reward ? 1 : -1) == 3 ? "accept" : lead < 0 ? "restore" : "count";
                Equal(expected, t.Event, "trial " + t.Number);
                if (expected == "try") (open, lead) = (t.Cue, 0);
                if (expected is "accept" or "restore") open = -1;
            }
        });

        test("signs: a probe is checked against the machine it used, before and after practice", () =>
        {
            static Life Machine(SignsSession s, string field) => (Life)typeof(SignsSession).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(s)!;
            static string Checks(SignsSession s, bool practiced) => string.Join(" ", s.Ask(0, true, practiced).StateUnchanged, s.Ask(1, false, practiced).StateUnchanged, s.Direct(0, practiced).StateUnchanged, s.Direct(1, practiced).StateUnchanged);
            const string good = "True True True True", bad = "False False False False";
            static void NotReady(SignsSession s)
            {
                try { s.Ask(0, true, true); } catch (PlaygroundRuleException e) when (e.Code == "not-ready") { return; }
                throw new Exception("a discarded machine still answered");
            }
            foreach (string id in new[] { "01", "02" })
            {
                var (s, _) = Open(id);
                Equal(good, Checks(s, false), "before practice");
                Practice(s);
                Equal(good + "|" + good, Checks(s, false) + "|" + Checks(s, true), "after practice");
                Machine(s, "after").Step();
                Equal(good + "|" + bad, Checks(s, false) + "|" + Checks(s, true), "the practiced machine was changed");
                s.StartPractice();
                NotReady(s);
                s.Practice(0);
                s.StopPractice();
                NotReady(s);
                Practice(s);
                Equal(good, Checks(s, true), "a new practice has its own check");
                Machine(s, "before").Step();
                Equal(bad + "|" + good, Checks(s, false) + "|" + Checks(s, true), "the first machine was changed");
                string other = id == "01" ? "02" : "01";
                s.Open(other, Data(other));
                NotReady(s);
                Practice(s);
                Equal(good + "|" + good, Checks(s, false) + "|" + Checks(s, true), "another start");
            }
        });

        test("signs: a damaged example is refused and the open one stays usable", () =>
        {
            var (s, _) = Open("01");
            string json = Data("01");
            foreach (string bad in new[] { "{", Data("02"), json.Replace("\"Hits\":0,\"Places\":4", "\"Hits\":1,\"Places\":4"), json.Replace("\"Tick\":", "\"Tick\":1") })
            {
                try { s.Open("01", bad); } catch (PlaygroundRuleException e) when (e.Code == "damaged") { continue; }
                throw new Exception("damaged data was accepted");
            }
            Equal(true, s.Ask(0, false, false).Hit, "still usable");
            Equal(true, Practice(s).Results![0].MatchesRecord, "practice still works");
        });
    }
}
