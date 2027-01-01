using System.Text.Json;
using Anam.Playground;
using Anam.Playground.Circuits;
using Anam.Playground.Cookies;
using Anam.Playground.Drawing;
using Anam.Playground.Study;

const int RedCircle = 0, RedSquare = 1, BlueCircle = 2, BlueSquare = 3;
const int Stand = 0, Sit = 1;

int failures = 0;
void Test(string name, Action body)
{
    try { body(); Console.WriteLine($"PASS {name}"); }
    catch (Exception e) { failures++; Console.WriteLine($"FAIL {name}: {e.Message}"); }
}
void Equal<T>(T expected, T actual, string what)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new Exception($"{what}: expected {expected}, got {actual}");
}
void Throws(string code, Action body)
{
    try { body(); }
    catch (PlaygroundRuleException e) when (e.Code == code) { return; }
    throw new Exception($"expected rule '{code}'");
}

// The guided lesson: two teaching cards under "stand for circles", then the split.
PlaygroundSession Taught()
{
    var s = new PlaygroundSession();
    var d1 = s.Predict(RedCircle);
    Equal(Stand, d1.Action, "first card");
    s.Observe(Stand);
    var d2 = s.Predict(BlueCircle);
    Equal(Sit, d2.Action, "second card (Adam guesses wrong, which is what teaches him)");
    var f2 = s.Observe(Stand);
    Equal(true, f2.ForecastsDiffered, "color and shape disagreed");
    Equal(Feature.Shape, f2.CreditedFeature, "shape was right");
    Equal(-1, f2.PreferenceAfter, "RAM[0] after the lesson");
    return s;
}

Test("guided lesson leaves RAM[0] = -1 (favors shape)", () => Taught());

Test("fork: A keeps -1, B starts at 0, both forget task answers", () =>
{
    var s = Taught();
    var (a, b) = s.SplitCopies();
    Equal(-1, a.Preference, "A byte");
    Equal(0, b.Preference, "B byte");
    Equal((0, 0), (a.ColorVotes, a.ShapeVotes), "A votes cleared");
    Equal((0, 0), (b.ColorVotes, b.ShapeVotes), "B votes cleared");
    Equal(-1, s.Checkpoint!.Preference, "checkpoint unchanged");
});

(Decision A, Decision B) PlayEnding(PlaygroundSession s, int secondAnswer)
{
    var (a1, b1) = s.PredictBoth(RedCircle);
    Equal((Stand, Stand), (a1.Action, b1.Action), "both stand on the first new card");
    s.ObserveBoth(Sit);
    var pair = s.PredictBoth(RedSquare);
    s.ObserveBoth(secondAnswer);
    return pair;
}

Test("shape-rule ending: A stands (right), B sits (wrong)", () =>
{
    var s = Taught();
    s.SplitCopies();
    var (a, b) = PlayEnding(s, secondAnswer: Stand);
    Equal(Stand, a.Action, "A");
    Equal(Sit, b.Action, "B");
    Equal(Feature.Shape, a.Basis, "A followed shape");
    Equal(Feature.Color, b.Basis, "B followed color");
    Equal(true, b.Tie, "B broke a tie");
    Equal((a.ColorVotes, a.ShapeVotes, a.ColorForecast, a.ShapeForecast),
          (b.ColorVotes, b.ShapeVotes, b.ColorForecast, b.ShapeForecast), "everything but the byte is identical");
});

Test("color-rule ending from the same checkpoint: identical predictions, B is right", () =>
{
    var s = Taught();
    s.SplitCopies();
    PlayEnding(s, secondAnswer: Stand);
    s.Rewind();
    var (a, b) = PlayEnding(s, secondAnswer: Sit);
    Equal(Stand, a.Action, "A still stands");
    Equal(Sit, b.Action, "B still sits, and is now right");
});

Test("rewind recreates the split exactly", () =>
{
    var s = Taught();
    var first = s.SplitCopies();
    s.PredictBoth(BlueSquare); s.ObserveBoth(Sit);
    var again = s.Rewind();
    Equal(first.A, again.A, "A view");
    Equal(first.B, again.B, "B view");
});

Test("both copies always receive identical inputs", () =>
{
    var s = Taught();
    s.SplitCopies();
    var rng = new Random(7);
    for (int i = 0; i < 40; i++)
    {
        int cue = rng.Next(4);
        var (da, db) = s.PredictBoth(cue);
        Equal(da.Cue, db.Cue, "same card");
        var (fa, fb) = s.ObserveBoth(rng.Next(2));
        Equal(fa.Desired, fb.Desired, "same answer");
        Equal(s.CopyA.Trials, s.CopyB.Trials, "same number of trials");
    }
});

Test("a zero byte makes the copies indistinguishable", () =>
{
    var s = new PlaygroundSession();
    s.Predict(RedCircle); s.Observe(Stand);   // forecasts agreed: nothing to compare yet
    var (a, b) = s.SplitCopies();
    Equal(0, a.Preference, "A byte");
    var rng = new Random(3);
    for (int i = 0; i < 20; i++)
    {
        var (da, db) = s.PredictBoth(rng.Next(4));
        Equal(da.Action, db.Action, "same prediction");
        s.ObserveBoth(rng.Next(2));
    }
});

Test("new rule keeps the byte and clears the votes; start over clears everything", () =>
{
    var s = Taught();
    var kept = s.NewRule();
    Equal(-1, kept.Preference, "byte kept");
    Equal((0, 0), (kept.ColorVotes, kept.ShapeVotes), "votes cleared");
    var fresh = s.StartOver();
    Equal(0, fresh.Preference, "byte cleared");
    Equal(0, fresh.Trials, "no trials");
    Equal(false, s.Split, "single Adam");
});

Test("rejoin continues with the Adam from before the split", () =>
{
    var s = Taught();
    s.SplitCopies();
    s.PredictBoth(RedCircle); s.ObserveBoth(Sit);
    var back = s.Rejoin();
    Equal(-1, back.Preference, "pre-split byte");
    Equal(2, back.Trials, "pre-split trials");
});

Test("double taps and out-of-order feedback are refused", () =>
{
    var s = new PlaygroundSession();
    Throws("no-prediction", () => s.Observe(Sit));
    s.Predict(RedCircle);
    Throws("pending", () => s.Predict(BlueCircle));
    Throws("pending", () => s.SplitCopies());
    Throws("pending", () => s.NewRule());
    s.Observe(Stand);
    s.SplitCopies();
    Throws("no-prediction", () => s.ObserveBoth(Sit));
    s.PredictBoth(RedSquare);
    Throws("pending", () => s.PredictBoth(RedSquare));
    Throws("split", () => s.Predict(RedCircle));
    Throws("bad-action", () => s.ObserveBoth(2));
});

Test("explanation matches the machine on 2,000 random trials across rules", () =>
{
    var s = new PlaygroundSession();
    var rng = new Random(11);
    for (int i = 0; i < 2000; i++)
    {
        if (i % 100 == 99) s.StartOver();
        else if (i % 8 == 7) s.NewRule();
        var d = s.Predict(rng.Next(4));   // Predict throws if the restated comparison disagrees
        Equal(d.Basis == Feature.Shape ? d.ShapeForecast : d.ColorForecast, d.Action, "chosen forecast");
        if (d.Preference is < -4 or > 4) throw new Exception("preference out of the program's +/-4 bound");
        s.Observe(rng.Next(2));
        if (s.TotalTrials >= PlaygroundSession.MaxTrials - 1) s.StartOver();
    }
});

Test("a session is bounded", () =>
{
    var s = new PlaygroundSession();
    for (int i = 0; i < PlaygroundSession.MaxTrials; i++)
    {
        if (i % 50 == 49) s.NewRule();
        s.Predict(i % 4); s.Observe(i & 1);
    }
    Throws("budget", () => s.Predict(RedCircle));
    s.StartOver();
    s.Predict(RedCircle);
});

// ---- Phase 2: instruction recordings rebuilt from the machine's audit ---------------------------

Test("recording of a card: every instruction, ending in SEND of the answer and HALT", () =>
{
    var s = new PlaygroundSession();
    Equal<ActivationTrace?>(null, s.Trace("adam", "answer"), "nothing recorded yet");
    var d = s.Predict(BlueCircle);
    Equal<ActivationTrace?>(null, s.Trace("adam", "lesson"), "no lesson while waiting");
    var t = s.Trace("adam", "answer")!;
    Equal(true, t.Verified, "replay reproduces RAM");
    Equal(BlueCircle, t.Input, "input spike");
    // The reported count also includes the 3-instruction output neuron (READ, STR, HALT).
    Equal(d.Instructions - 3, (long)t.Steps.Count, "recorded instructions");
    var send = t.Steps.Single(x => x.Text.StartsWith("SEND", StringComparison.Ordinal));
    Equal(d.Action, send.Registers[0], "the sent register is the answer");
    Equal("HALT", t.Steps[^1].Text, "ends by halting");
    Equal(1, t.RamAfter[10], "waiting flag set");
    Equal(BlueCircle, t.RamAfter[9], "last card stored");
});

Test("recording of the lesson that moved the byte", () =>
{
    var s = Taught();
    var t = s.Trace("adam", "lesson")!;
    Equal(4 + Stand, t.Input, "lesson spike");
    Equal(0, t.RamBefore[0], "byte before");
    Equal(255, t.RamAfter[0], "byte after (-1)");
    var store = t.Steps.Single(x => x.WriteAddress == 0);
    Equal((0, 255), (store.WriteBefore!.Value, store.WriteAfter!.Value), "the one write to RAM[0]");
    Equal(0, t.RamAfter[10], "no longer waiting");
});

Test("at the key card the copies' RAM differs only in byte 0, and their paths split at the comparison", () =>
{
    var s = Taught();
    s.SplitCopies();
    s.PredictBoth(RedCircle); s.ObserveBoth(Sit);
    s.PredictBoth(RedSquare);
    var ta = s.Trace("a", "answer")!;
    var tb = s.Trace("b", "answer")!;
    var differing = Enumerable.Range(0, 256).Where(i => ta.RamBefore[i] != tb.RamBefore[i]).ToArray();
    Equal("0", string.Join(",", differing), "RAM cells that differ before the card");
    int first = Enumerable.Range(0, Math.Min(ta.Steps.Count, tb.Steps.Count)).First(i => ta.Steps[i].Pc != tb.Steps[i].Pc);
    Equal(true, ta.Steps[first - 1].Text.StartsWith("JZ", StringComparison.Ordinal), "they part at a branch");
});

Test("replay verifies against the machine on 600 random cards and lessons", () =>
{
    var s = new PlaygroundSession();
    var rng = new Random(5);
    for (int i = 0; i < 600 && s.TotalTrials < PlaygroundSession.MaxTrials; i++)
    {
        if (i % 9 == 8) s.NewRule();
        s.Predict(rng.Next(4));
        Equal(true, s.Trace("adam", "answer")!.Verified, "answer");
        s.Observe(rng.Next(2));
        Equal(true, s.Trace("adam", "lesson")!.Verified, "lesson");
    }
});

Test("the decoded program covers the whole bytecode", () =>
{
    var lines = NeuronTrace.Program;
    Equal(0, lines[0].Pc, "starts at 0");
    for (int i = 1; i < lines.Count; i++) Equal(lines[i - 1].Pc + lines[i - 1].Length, lines[i].Pc, "contiguous");
    Equal("READ R0", lines[0].Text, "first instruction");
});

// ---- Phase 3: Circuit Designer on the real VM -------------------------------------------------

CircuitSession Built(CircuitDesign d, CircuitSession? s = null)
{
    s ??= new CircuitSession();
    var r = s.Apply(d, fresh: true);
    if (!r.Ok) throw new Exception("build failed: " + string.Join("; ", r.Errors.Select(e => $"{e.NodeId}:{e.Line} {e.Message}")));
    return s;
}
List<CircuitEvent> Round(CircuitSession s, int value)
{
    var (ok, code, message, events) = s.Send(value);
    if (!ok) throw new Exception($"send {value} refused: {code} {message}");
    var all = events.ToList();
    for (int i = 0; i < 300 && !s.Idle; i++)
    {
        var step = s.Step();
        if (!step.Ok) throw new Exception($"step refused: {step.Code} {step.Message}");
        all.AddRange(step.Events);
    }
    if (!s.Idle) throw new Exception("round did not drain");
    return all;
}
int? DeliveredTo(List<CircuitEvent> round, string node) =>
    round.LastOrDefault(e => e.Kind == "activation" && e.From == node) is { } a ? a.Payload : null;
CircuitDesign WithSource(CircuitDesign d, string id, string source) =>
    d with { Nodes = d.Nodes.Select(n => n.Id == id ? n with { Source = source } : n).ToArray() };
CircuitDesign Simple(string a, string b, params (string, string)[] edges) => new(1, "test",
    [new("a", "A", a, 0, 0), new("b", "B", b, 0, 0), new("c", "C", CircuitExamples.Lamp, 0, 0, Watch: 0, Display: "lamp")],
    edges.Select(e => new CircuitEdge(e.Item1, e.Item2)).ToArray(), "a");
void AllVerified(CircuitSession s, IEnumerable<CircuitEvent> events)
{
    foreach (var a in events.Where(e => e.Kind == "activation" && e.Fault is null))
        Equal("verified", s.Trace(a.ActivationId!.Value)!.Trace.Status, $"replay of {a.From} at tick {a.Tick}");
}

Test("threshold: 0, 7, 8, 255 light the lamp 0, 0, 1, 1; threshold 6 lights it for 7", () =>
{
    var s = Built(CircuitExamples.ThresholdCircuit());
    var got = new[] { 0, 7, 8, 255 }.Select(v => { var r = Round(s, v); AllVerified(s, r); return DeliveredTo(r, "lamp"); }).ToArray();
    Equal("0,0,1,1", string.Join(",", got), "lamp deliveries");
    var r7 = Round(s, 7);
    Equal(7, r7.Single(e => e.Kind == "queued" && e.From == "relay").Payload, "first wire carries 7");
    Equal(0, r7.Single(e => e.Kind == "queued" && e.From == "threshold").Payload, "second wire carries 0: a delivered zero");
    var rebuilt = s.Apply(WithSource(CircuitExamples.ThresholdCircuit(), "threshold", CircuitExamples.Threshold(6)), fresh: false);
    Equal("rebuild", rebuilt.Mode, "rebuild in place");
    Equal(1, DeliveredTo(Round(s, 7), "lamp"), "7 > 6");
});

Test("a disconnected lamp reports no delivery, and keeps its old value", () =>
{
    var s = Built(CircuitExamples.ThresholdCircuit());
    Round(s, 9);
    var cut = CircuitExamples.ThresholdCircuit() with { Edges = [new("relay", "threshold")] };
    Equal(true, s.Apply(cut, fresh: false).Ok, "rewire");
    var r = Round(s, 9);
    Equal<int?>(null, DeliveredTo(r, "lamp"), "no activation of the lamp");
    Equal(1, s.Snapshot().Nodes.Single(n => n.Id == "lamp").WatchValue ?? -1, "retained value from the earlier round");
});

Test("fan-out: input 5 reaches both thresholds in the same tick; lamps get 1 and 0", () =>
{
    var s = Built(CircuitExamples.FanOut());
    var r = Round(s, 5);
    var accepted = r.Where(e => e.Kind == "accepted" && e.From == "relay").ToArray();
    Equal(2, accepted.Length, "two deliveries from one SEND");
    Equal(accepted[0].Tick, accepted[1].Tick, "same logical tick");
    Equal((1, 0), (DeliveredTo(r, "lampLow") ?? -1, DeliveredTo(r, "lampHigh") ?? -1), "lamp readings");
    AllVerified(s, r);
});

Test("AND with memory: all four pairs back to back; the first input of a pair emits nothing", () =>
{
    var s = Built(CircuitExamples.AndWithMemory());
    foreach (var (a, b, expected) in new[] { (1, 1, 1), (1, 0, 0), (0, 1, 0), (0, 0, 0), (1, 1, 1) })
    {
        Equal<int?>(null, DeliveredTo(Round(s, a), "lamp"), $"after A={a}");
        Equal(1, s.Memory("and")[1], "phase: waiting for B");
        var rb = Round(s, b);
        Equal(expected, DeliveredTo(rb, "lamp") ?? -1, $"{a} AND {b}");
        Equal(0, s.Memory("and")[1], "phase reset");
        AllVerified(s, rb);
    }
});

Test("adaptive neuron: 0, 3, 0, 2, 0 predicts 0, 1, 0; answers send nothing; cue 1 is unaffected", () =>
{
    var s = Built(CircuitExamples.Adaptive());
    var predictions = new List<int>();
    foreach (var v in new[] { 0, 3, 0, 2, 0 })
    {
        var r = Round(s, v);
        var p = DeliveredTo(r, "prediction");
        if (v >= 2) Equal<int?>(null, p, $"observation {v} sends nothing");
        else predictions.Add(p ?? -1);
    }
    Equal("0,1,0", string.Join(",", predictions), "predictions");
    Equal(0, s.Memory("learner")[1], "cue 1 never written");
    var before = s.Memory("learner")[..3];
    Round(s, 1); Round(s, 3);   // teach cue 1 = 1
    Round(s, 3);                // an answer with no question pending
    Equal(1, s.Memory("learner")[1], "cue 1 learned");
    Equal(before[0], s.Memory("learner")[0], "cue 0 untouched");
    Equal(0, s.Memory("learner")[2], "nothing pending");
    Equal(1, DeliveredTo(Round(s, 1), "prediction") ?? -1, "cue 1 predicts 1");
    Equal(0, DeliveredTo(Round(s, 0), "prediction") ?? -1, "cue 0 still predicts 0");
});

Test("A → B → A: three activations, one rejected duplicate, the queue drains; a new input starts again", () =>
{
    var s = Built(Simple(CircuitExamples.Relay, CircuitExamples.Relay, ("a", "b"), ("b", "a")));
    for (int round = 0; round < 2; round++)
    {
        var r = Round(s, 9);
        Equal(3, r.Count(e => e.Kind == "activation"), "activations");
        var rejected = r.Single(e => e.Kind == "rejected");
        Equal(("a", "b"), (rejected.From, rejected.To ?? ""), "the second A → B");
        Equal(true, rejected.Reason!.StartsWith("duplicate", StringComparison.Ordinal), "reason");
        Equal(0, s.Pending, "queue empty");
    }
});

Test("two SENDs to one neighbor queue twice, activate it once; a second source still reaches it", () =>
{
    var s = Built(Simple("READ R0\nSEND R0\nCONST R1 99\nSEND R1\nHALT", CircuitExamples.Relay, ("a", "c"), ("a", "b"), ("b", "c")));
    var r = Round(s, 5);
    Equal(2, r.Count(e => e.Kind == "queued" && e.From == "a" && e.To == "c"), "both packets queued");
    var toC = r.Where(e => e.Kind is "accepted" or "rejected" && e.To == "c").Select(e => $"{e.From}:{e.Kind}:{e.Payload}").ToArray();
    Equal("a:accepted:5,a:rejected:99,b:accepted:5", string.Join(",", toC), "receiver decisions");
    Equal(2, r.Count(e => e.Kind == "activation" && e.From == "c"), "C ran for A's first message and for B's");
});

Test("queue pressure: 11 SENDs on 3 wires queue 32 packets, then the sender faults; nothing is invented", () =>
{
    var src = "READ R0\n" + string.Concat(Enumerable.Repeat("SEND R0\n", 11)) + "HALT";
    var d = new CircuitDesign(1, "pressure",
        [new("s", "S", src), new("x", "X", CircuitExamples.Lamp), new("y", "Y", CircuitExamples.Lamp), new("z", "Z", CircuitExamples.Lamp)],
        [new("s", "x"), new("s", "y"), new("s", "z")], "s");
    var s = Built(d);
    s.Send(1);
    var first = s.Step();
    Equal(32, first.Events.Count(e => e.Kind == "queued"), "packets queued before the fault");
    Equal(32, s.Pending, "inspectable before the next tick");
    var act = first.Events.Single(e => e.Kind == "activation");
    Equal("Local-v1 transport queue exhausted.", act.Fault, "fault");
    var t = s.Trace(act.ActivationId!.Value)!.Trace;
    Equal(("faulted", false), (t.Status, t.Verified), "faulted, not verified");
    Equal("SEND R0", t.Steps[^1].Text, "stops at the SEND that faulted");
    var rest = new List<CircuitEvent>();
    while (!s.Idle) rest.AddRange(s.Step().Events);
    Equal(3, rest.Count(e => e.Kind == "accepted"), "one delivery per wire");
    Equal(29, rest.Count(e => e.Kind == "rejected"), "the rest are duplicates");
});

Test("a program loop faults at the budget: inspectable prefix, no HALT, no verified badge", () =>
{
    var s = Built(Simple("again: JMP again", CircuitExamples.Relay, ("a", "b")));
    var r = Round(s, 1);
    var act = r.Single(e => e.Kind == "activation");
    Equal("Per-spike instruction budget exceeded.", act.Fault, "fault");
    var t = s.Trace(act.ActivationId!.Value)!.Trace;
    Equal(("faulted", false, CircuitSession.InstructionBudget), (t.Status, t.Verified, t.Steps.Count), "trace");
    Equal(false, t.Steps.Any(x => x.Text == "HALT"), "no synthetic HALT");
    Equal(0, r.Count(e => e.Kind == "queued"), "nothing sent");
});

Test("one round at a time; rebuild waits for an empty queue; low limits stop without resetting", () =>
{
    var s = Built(CircuitExamples.ThresholdCircuit());
    s.Send(3);
    Equal("busy", s.Send(4).Code, "second send refused");
    Equal("busy", s.Apply(CircuitExamples.ThresholdCircuit(), fresh: false).Code, "rebuild refused");
    while (!s.Idle) s.Step();
    var low = Built(CircuitExamples.Adaptive(), new CircuitSession((160_000, 8_192, 2_000_000, 2)));
    Round(low, 0); Round(low, 3);
    var third = low.Send(0);
    Equal(("correlation", false), (third.Code ?? "", third.Ok), "out of round numbers");
    Equal(1, low.Memory("learner")[0], "learned state kept, no implicit reset");
    Equal("halted", low.Send(0).Code, "stays stopped");
    Equal(true, low.Reset().Ok, "reset recovers");
    Equal(0, low.Memory("learner")[0], "reset clears RAM");
    var tiny = Built(CircuitExamples.ThresholdCircuit(), new CircuitSession((160_000, 4, 2_000_000, 100)));
    Round(tiny, 1);
    tiny.Send(1);
    var steps = new List<string?>();
    while (!tiny.Idle && tiny.Halted is null) steps.Add(tiny.Step().Code);
    Equal("deliveries", steps.Last(), "delivery budget guard");
});

Test("rebuild keeps learned RAM; reset clears it; an old recording still shows its old source", () =>
{
    var s = Built(CircuitExamples.Adaptive());
    var asked = Round(s, 0);
    Round(s, 3);
    int oldActivation = asked.First(e => e.Kind == "activation" && e.From == "learner").ActivationId!.Value;
    var edited = WithSource(CircuitExamples.Adaptive(), "learner", "; edited comment\n" + CircuitExamples.AdaptiveSource);
    Equal("rebuild", s.Apply(edited, fresh: false).Mode, "rebuild");
    Equal(1, DeliveredTo(Round(s, 0), "prediction") ?? -1, "learned answer survives the rebuild");
    var old = s.Trace(oldActivation)!;
    Equal((1, false), (old.Revision, old.Source.StartsWith("; edited", StringComparison.Ordinal)), "old trace, old source");
    Equal(true, old.Trace.Verified, "old trace still verified");
    s.Reset();
    Equal(0, DeliveredTo(Round(s, 0), "prediction") ?? -1, "reset forgets");
});

Test("deleting and adding neurons never leaks state; slots run out only with a clear refusal", () =>
{
    var s = Built(CircuitExamples.Adaptive());
    Round(s, 0); Round(s, 3);
    var d = CircuitExamples.Adaptive();
    var replaced = d with
    {
        Nodes = [d.Nodes[0] with { Id = "learner2", Name = "New learner" }, d.Nodes[1]],
        Edges = [new("learner2", "prediction")], Input = "learner2",
    };
    Equal(true, s.Apply(replaced, fresh: false).Ok, "replace the trained neuron");
    Equal(0, s.Memory("learner2")[0], "the new neuron starts clean");
    Equal(0, DeliveredTo(Round(s, 0), "prediction") ?? -1, "no learned answer leaks in");
    var lamp = CircuitExamples.Lamp;
    var crowd = replaced with { Nodes = [.. replaced.Nodes, .. Enumerable.Range(0, 6).Select(i => new CircuitNode($"n{i}", $"N{i}", lamp))] };
    var full = s.Apply(crowd, fresh: false);
    Equal(("slots", false), (full.Code ?? "", full.Ok), "only 8 slots per machine lifetime");
    Equal(0, DeliveredTo(Round(s, 0), "prediction") ?? -1, "the refused build changed nothing");
});

Test("source map: comments, standalone and inline labels, branches", () =>
{
    var src = "; header\n\nREAD R0  ; comment\nstart:\nloop: JZ R0 done\nCONST R1 1\nSUB R0 R1\nJMP loop\ndone:\n  HALT\n";
    var errors = new List<BuildError>();
    var c = CircuitCompiler.Compile("n", src, errors)!;
    Equal(true, c.SourceMapVerified, "verified");
    Equal("3,5,6,7,8,10", string.Join(",", c.Lines.Select(l => l.SourceLine)), "source lines");
    Equal("start,loop", string.Join(",", c.Lines[1].Labels!), "labels sharing an address");
    Equal("done", string.Join(",", c.Lines[^1].Labels!), "label-only line before HALT");
});

Test("invalid designs are refused with node and line, and the working machine is untouched", () =>
{
    var s = Built(CircuitExamples.ThresholdCircuit());
    Round(s, 9);
    var bad = s.Apply(WithSource(CircuitExamples.ThresholdCircuit(), "threshold", "READ R0\nCONST R9 7\nHALT"), fresh: false);
    Equal(("threshold", 2), (bad.Errors[0].NodeId ?? "", bad.Errors[0].Line ?? 0), "points at the line");
    var unsupported = s.Apply(WithSource(CircuitExamples.ThresholdCircuit(), "relay", "READ R0\nLDI R1 R0\nHALT"), fresh: false);
    Equal(true, unsupported.Errors[0].Message.Contains("does not support", StringComparison.Ordinal) && unsupported.Errors[0].Line == 2, "unsupported instruction");
    var label = s.Apply(WithSource(CircuitExamples.ThresholdCircuit(), "relay", "READ R0\nJZ R0 nowhere\nHALT"), fresh: false);
    Equal(true, label.Errors[0].Message.Contains("nowhere", StringComparison.Ordinal), "unknown label");
    var d = CircuitExamples.ThresholdCircuit();
    Equal(false, s.Apply(d with { Edges = [.. d.Edges, new("relay", "threshold")] }, false).Ok, "duplicate wire");
    Equal(false, s.Apply(d with { Edges = [new("relay", "relay")] }, false).Ok, "self-link");
    Equal(false, s.Apply(d with { Edges = [new("relay", "ghost")] }, false).Ok, "missing endpoint");
    Equal(false, s.Apply(d with { Nodes = Enumerable.Range(0, 9).Select(i => new CircuitNode($"n{i}", "N", "HALT")).ToArray(), Edges = [], Input = null }, false).Ok, "nine neurons");
    Equal(1, DeliveredTo(Round(s, 9), "lamp") ?? -1, "still runs the last good build");
});

Test("different programs at the same PC, and repeated activations of one neuron, all replay verified", () =>
{
    var s = Built(CircuitExamples.FanOut());
    var events = new List<CircuitEvent>();
    foreach (var v in new[] { 5, 2, 9, 0 }) events.AddRange(Round(s, v));
    var acts = events.Where(e => e.Kind == "activation").ToArray();
    Equal(true, acts.Count(a => a.From == "relay") == 4, "relay ran four times");
    var traces = acts.Select(a => s.Trace(a.ActivationId!.Value)!).ToArray();
    Equal(true, traces.All(t => t.Trace.Verified), "all verified");
    Equal("CONST R1 3|CONST R1 7|SEND R0", string.Join("|", new[] { "low", "high", "relay" }
        .Select(id => traces.First(t => t.NodeId == id).Trace.Steps[1].Text)), "pc 2 differs per program");
});

Test("a design round-trips through JSON and replays the same events from reset", () =>
{
    var json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    foreach (var d in CircuitExamples.All())
    {
        var back = JsonSerializer.Deserialize<CircuitDesign>(JsonSerializer.Serialize(d, json), json)!;
        string Run(CircuitDesign x)
        {
            var s = Built(x);
            return string.Join(";", x.Example!.SuggestedInputs.SelectMany(v => Round(s, v))
                .Select(e => $"{e.Tick}:{e.Kind}:{e.From}>{e.To}:{e.Payload}:{e.Fault}"));
        }
        Equal(Run(d), Run(back), $"{d.Title} events");
    }
});

Test("review: Set as input is refused while busy and changes only the entry point", () =>
{
    var s = Built(CircuitExamples.ThresholdCircuit());
    s.Send(9);
    var busy = s.SetInput("threshold");
    Equal(("busy", false), (busy.Code ?? "", busy.Ok), "refused mid-round");
    Equal("relay", s.Snapshot().Input ?? "", "input unchanged");
    while (!s.Idle) s.Step();
    Equal("relay", Round(s, 9).First(e => e.Kind == "accepted").To ?? "", "next input still goes to Relay");
    Equal(true, s.SetInput("threshold").Ok, "idle: accepted");
    var r = Round(s, 7);
    Equal("threshold", r.First(e => e.Kind == "accepted").To ?? "", "input now enters at Threshold");
    Equal(0, DeliveredTo(r, "lamp") ?? -1, "the built program (CONST R1 7) is unchanged");
    var ghost = s.SetInput("ghost");
    Equal(("missing", false), (ghost.Code ?? "", ghost.Ok), "unknown neuron refused");
});

Test("review: a budget fault ending on a register write leaves the last result unknown", () =>
{
    var s = Built(Simple("CONST R1 1\nagain: ADD R0 R1\nJMP again", CircuitExamples.Lamp, ("a", "b")));
    var act = Round(s, 0).Single(e => e.Kind == "activation");
    var t = s.Trace(act.ActivationId!.Value)!.Trace;
    var last = t.Steps[^1];
    Equal(("ADD R0 R1", 127), (last.Text, last.Registers[0]), "last step and its recorded input");
    Equal(true, last.RegistersAfter is null, "result not confirmed by the audit");
    Equal(128, t.Steps[^2].RegistersAfter![0] + 1, "earlier steps keep confirmed results");
    var ok = Built(CircuitExamples.ThresholdCircuit());
    var h = ok.Trace(Round(ok, 1).First(e => e.Kind == "activation").ActivationId!.Value)!.Trace;
    Equal(true, h.Steps[^1].Text == "HALT" && h.Steps[^1].RegistersAfter is not null, "HALT keeps its registers");
});

Test("review: a fault blocks new inputs until a real fix or reset (empty queue)", () =>
{
    var d = Simple("again: JMP again", CircuitExamples.Relay, ("a", "b"));
    var s = Built(d);
    Round(s, 1);
    Equal(true, s.Fault is not null && s.Idle, "faulted with an empty queue");
    Equal("faulted", s.Send(1).Code, "send refused");
    Equal(true, s.Apply(d, fresh: false).Ok && s.Fault is not null, "rebuilding the same design does not clear it");
    Equal(false, s.Apply(WithSource(d, "a", "JMP nowhere"), fresh: false).Ok, "failed rebuild");
    Equal("faulted", s.Send(1).Code, "still refused after a failed rebuild");
    Equal(true, s.Apply(WithSource(d, "a", CircuitExamples.Relay), fresh: false).Ok, "corrective rebuild");
    Equal<string?>(null, s.Fault, "cleared");
    Equal(1, DeliveredTo(Round(s, 1), "b") ?? -1, "runs again");
});

Test("review: a partial fan-out fault can be stepped out but blocks new inputs; reset clears it", () =>
{
    var src = "READ R0\n" + string.Concat(Enumerable.Repeat("SEND R0\n", 11)) + "HALT";
    var d = new CircuitDesign(1, "pressure",
        [new("s", "S", src), new("x", "X", CircuitExamples.Lamp), new("y", "Y", CircuitExamples.Lamp), new("z", "Z", CircuitExamples.Lamp)],
        [new("s", "x"), new("s", "y"), new("s", "z")], "s");
    var s = Built(d);
    s.Send(1);
    s.Step();
    Equal(true, s.Fault is not null && s.Pending == 32, "faulted with packets queued");
    Equal("faulted", s.Send(1).Code, "refused while packets remain");
    int steps = 0;
    while (!s.Idle) { Equal(true, s.Step().Ok, "manual step"); steps++; }
    Equal(true, steps > 0, "queued packets were delivered");
    Equal("faulted", s.Send(1).Code, "after draining, still refused");
    Equal(true, s.Reset().Ok && s.Fault is null, "reset clears the fault");
    Equal(true, s.Send(1).Ok, "accepts input again");
});

// ---- Phase 3, editor: saved files and presentation-only edits ----------------------------------

Test("saved files: every example exports, re-imports identically and replays the same events", () =>
{
    foreach (var d in CircuitExamples.All())
    {
        var text = CircuitJson.Serialize(d);
        var errors = new List<BuildError>();
        var back = CircuitJson.Parse(text, errors);
        Equal(0, errors.Count, $"{d.Title} imports");
        Equal(text, CircuitJson.Serialize(back!), $"{d.Title} canonical text is stable");
        string Run(CircuitDesign x)
        {
            var s = Built(x);
            return string.Join(";", x.Example!.SuggestedInputs.SelectMany(v => Round(s, v)).Select(e => $"{e.Tick}:{e.Kind}:{e.From}>{e.To}:{e.Payload}"));
        }
        Equal(Run(d), Run(back!), $"{d.Title} same events from reset");
        var keys = string.Join(",", JsonDocument.Parse(text).RootElement.EnumerateObject().Select(p => p.Name));
        Equal("version,title,nodes,edges,input,example", keys, "design fields only, no execution state");
    }
});

Test("saved files: malformed and invalid documents are refused with a reason", () =>
{
    var good = CircuitJson.Serialize(CircuitExamples.ThresholdCircuit());
    string Why(string? text) { var e = new List<BuildError>(); return CircuitJson.Parse(text, e) is null ? e[0].Message : "accepted"; }
    var cases = new (string Name, string? Text, string Expect)[]
    {
        ("empty", "", "empty"),
        ("not json", "hello", "not a circuit design file"),
        ("truncated", good[..(good.Length / 2)], "not a circuit design file"),
        ("array", "[]", "not a circuit design file"),
        ("unknown field", good.Replace("\"title\"", "\"ram\": [1], \"title\""), "not a circuit design file"),
        ("missing nodes", "{\"version\":1,\"title\":\"x\",\"edges\":[]}", "not a circuit design file"),
        ("null node", "{\"version\":1,\"title\":\"x\",\"nodes\":[null],\"edges\":[]}", "empty entries"),
        ("future version", good.Replace("\"version\": 1", "\"version\": 2"), "Unsupported design version 2"),
        ("duplicate id", good.Replace("\"id\": \"lamp\"", "\"id\": \"relay\""), "share the id"),
        ("bad source", good.Replace("CONST R1 7", "CONST R9 7"), "Invalid register"),
        ("watch out of range", good.Replace("\"watch\": 0", "\"watch\": 300"), "watched cell"),
        ("missing input target", good.Replace("\"input\": \"relay\"", "\"input\": \"ghost\""), "input points to a missing"),
        ("too large", new string('x', CircuitJson.MaxDocumentChars + 1), "longer than 200,000 characters"),
    };
    foreach (var (name, text, expect) in cases)
        Equal(true, Why(text).Contains(expect, StringComparison.Ordinal), $"{name}: got '{Why(text)}'");
    Equal("accepted", Why(good), "the original still imports");
});

Test("saving: a working circuit always reopens; a file import would refuse is never produced", () =>
{
    CircuitDesign Many(int count, string source) => new(1, "Heavy",
        Enumerable.Range(1, count).Select(i => new CircuitNode($"n{i}", $"N{i}", source, X: i * 200)).ToList(),
        [], "n1");

    // Review case: valid programs whose comments are non-ASCII letters. Escaped as \uXXXX they would exceed the
    // import limit; written as themselves they fit, and the file opens again as the same design.
    var letters = Many(5, ";" + new string('ř', 7900) + "\nHALT");
    var saved = CircuitJson.Save(letters);
    Equal(null, saved.Refusal, "a working circuit is saved");
    Equal(0, saved.Errors.Count, "it builds");
    Equal(true, saved.Document!.Length <= CircuitJson.MaxDocumentChars, $"within the import limit ({saved.Document.Length} chars)");
    Equal(true, saved.Document.Contains("řřř", StringComparison.Ordinal), "letters are written as themselves");
    var errors = new List<BuildError>();
    var back = CircuitJson.Parse(saved.Document, errors);
    Equal(0, errors.Count, "the saved file opens again");
    Equal(saved.Document, CircuitJson.Serialize(back!), "as the same design");

    // Control characters still need six-character escapes: a design whose file would exceed the limit is refused
    // with the reason, and no document is produced for the page to mark as saved.
    var controls = CircuitJson.Save(Many(8, ";" + new string('\u0001', 7990) + "\nHALT"));
    Equal(null, controls.Document, "no document for an oversized file");
    Equal(true, controls.Refusal?.Contains("too large to save", StringComparison.Ordinal) == true, $"refused with the reason: {controls.Refusal}");

    // Every shipped example saves to exactly its canonical text.
    foreach (var d in CircuitExamples.All())
    {
        var s = CircuitJson.Save(d);
        Equal(CircuitJson.Serialize(d), s.Document, $"{d.Title} saves");
    }

    // Review case: the page checks a file's size in bytes before decoding it. A letter such as 漢 is one character
    // and three UTF-8 bytes, so a saved file can be far more bytes than characters. Any document within the character
    // limit must fit the byte limit, or the page would refuse a file the editor just saved.
    var wide = new CircuitDesign(1, "Demo",
        Enumerable.Range(0, 8).Select(i => new CircuitNode($"n{i}", $"N{i}", ";" + new string('漢', 5400) + "\nHALT", X: i * 200,
            Cells: Enumerable.Range(0, 256).ToDictionary(j => j, _ => new string('漢', 40)))).ToList(),
        [], "n0");
    var wideSaved = CircuitJson.Save(wide);
    Equal(null, wideSaved.Refusal, "a design of wide letters is saved");
    int wideBytes = System.Text.Encoding.UTF8.GetByteCount(wideSaved.Document!);
    Equal(true, wideBytes > 400_000, $"the file is larger in bytes than in characters ({wideBytes} bytes, {wideSaved.Document!.Length} chars)");
    Equal(true, wideBytes <= CircuitJson.MaxDocumentBytes, $"within the byte limit the page checks ({wideBytes} <= {CircuitJson.MaxDocumentBytes})");
    errors.Clear();
    var wideBack = CircuitJson.Parse(wideSaved.Document, errors);
    Equal(0, errors.Count, "the saved file opens again");
    Equal("Demo", wideBack!.Title, "with its title");
    Equal(true, wideBack.Nodes.All(n => n.Source.Contains(new string('漢', 5400), StringComparison.Ordinal) && n.Cells!.Count == 256 && n.Cells[255] == new string('漢', 40)),
        "and its programs and cell labels");

    // The byte limit holds for the worst case: every character at three bytes, or surrogate pairs at two per character.
    Equal(CircuitJson.MaxDocumentBytes, System.Text.Encoding.UTF8.GetByteCount(new string('漢', CircuitJson.MaxDocumentChars)), "three-byte letters");
    Equal(true, System.Text.Encoding.UTF8.GetByteCount(string.Concat(Enumerable.Repeat("😀", CircuitJson.MaxDocumentChars / 2))) <= CircuitJson.MaxDocumentBytes, "surrogate pairs");
});

Test("presentation edits keep the machine: rename, move and watch change without a rebuild", () =>
{
    var s = Built(CircuitExamples.Adaptive());
    var asked = Round(s, 1);
    Round(s, 3);
    int revision = s.Snapshot().Revision;
    var d = CircuitExamples.Adaptive();
    var draft = d with
    {
        Nodes = [d.Nodes[0] with { Name = "Student", X = 999, Watch = 1, Source = "HALT" }, d.Nodes[1],
                 new CircuitNode("extra", "Extra", "HALT")],
        Input = "prediction",
    };
    Equal(true, s.UpdatePresentation(draft).Ok, "accepted");
    var snap = s.Snapshot();
    Equal((revision, "learner"), (snap.Revision, snap.Input ?? ""), "no new revision, input untouched");
    Equal((1, 1), (snap.Nodes[0].Watch ?? -1, snap.Nodes[0].WatchValue ?? -1), "now watching the learned cell");
    Equal(2, snap.Nodes.Count, "unbuilt nodes are not added");
    Equal(1, DeliveredTo(Round(s, 1), "prediction") ?? -1, "program and memory unchanged");
    Equal("Student", s.Trace(asked.First(e => e.Kind == "activation").ActivationId!.Value)!.NodeName, "traces use the new name");
    Equal(false, s.UpdatePresentation(draft with { Nodes = [d.Nodes[0] with { Watch = 999 }, d.Nodes[1]] }).Ok, "an invalid watch is refused");
    s.Send(0);
    Equal(true, s.UpdatePresentation(draft).Ok, "allowed mid-round");
});

Test("duplicated and new neurons get clean slots; deleted ones stay unreachable", () =>
{
    var d = CircuitExamples.Adaptive();
    var s = Built(d);
    Round(s, 0); Round(s, 3);
    var copy = d.Nodes[0] with { Id = "learner-copy", Name = "Learner copy", X = d.Nodes[0].X + 40 };
    var withCopy = d with { Nodes = [d.Nodes[0], copy, d.Nodes[1]], Edges = [.. d.Edges, new("learner-copy", "prediction")] };
    Equal(true, s.Apply(withCopy, fresh: false).Ok, "duplicate built");
    Equal((1, 0), (s.Memory("learner")[0], s.Memory("learner-copy")[0]), "the copy has its own, empty memory");
    Equal(true, s.SetInput("learner-copy").Ok, "send to the copy");
    Equal(0, DeliveredTo(Round(s, 0), "prediction") ?? -1, "the copy has not learned anything");
    var deleted = withCopy with { Nodes = [copy, d.Nodes[1]], Edges = [new("learner-copy", "prediction")], Input = "learner-copy" };
    Equal(true, s.Apply(deleted, fresh: false).Ok, "original deleted");
    Equal(0, s.Memory("learner").Length, "the deleted neuron is gone from the design");
    var r = Round(s, 0);
    Equal(false, r.Any(e => e.From == "learner" || e.To == "learner"), "nothing reaches the retired slot");
});

// ---- Rerun the Study: the frozen history runner against the archived ANAM-L2L-01 runs ----

string StudyFile(string relative)
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
    {
        var path = Path.Combine(dir.FullName, "research", "learning-to-learn-v1", relative);
        if (File.Exists(path)) return File.ReadAllText(path);
    }
    throw new FileNotFoundException(relative);
}
StudySession Confirmation()
{
    var s = new StudySession();
    s.LoadConfirmation(StudyFile("plans/confirmation-v1.json"), StudyFile("runs/confirmation-main/histories.jsonl"));
    return s;
}
PanelProgress? panel = null;

Test("study: only the registered plan and the archived run load", () =>
{
    string plan = StudyFile("plans/confirmation-v1.json"), archive = StudyFile("runs/confirmation-main/histories.jsonl");
    Throws("bad-plan", () => new StudySession().LoadConfirmation(plan.Replace("\"axis\": 0", "\"axis\": 1"), archive));
    Throws("bad-archive", () => new StudySession().LoadConfirmation(plan, archive.Replace("\"errors\":5", "\"errors\":4")));
    Throws("not-loaded", () => new StudySession().Step(StudySession.Confirmation));
    Equal(96, Confirmation().Histories(StudySession.Confirmation).Count, "96 confirmation histories");
});

Test("study: the whole confirmation panel reproduces the archived run byte for byte", () =>
{
    var s = Confirmation();
    var clock = System.Diagnostics.Stopwatch.StartNew();
    PanelProgress p;
    do p = s.Step(StudySession.Confirmation); while (p.Completed < p.Total);
    panel = p;
    Console.WriteLine($"     ({p.Total} histories in {clock.Elapsed.TotalSeconds:F1} s natively)");
    Equal(96, p.Matching, "every line matches its archived line");
    Equal(StudySession.ConfirmationHistoriesSha256, p.Sha256, "SHA-256 of the rerun histories");
    Equal(true, p.Reproduced, "reproduced");
    int[] Errors(int i) => p.Arms.Select(a => a.PositionErrors[i]).ToArray();
    Equal("373 570 574", string.Join(' ', p.Arms.Select(a => a.Errors)), "errors per arm");
    Equal("3072 3072 3072", string.Join(' ', p.Arms.Select(a => a.N)), "predictions per arm");
    Equal("196 196 196", string.Join(' ', Errors(0)), "first opportunity");
    Equal("31 117 117", string.Join(' ', Errors(1)), "second opportunity");
    Equal("18 22 22", string.Join(' ', Errors(7)), "eighth opportunity");
    Equal("179 191 188", string.Join(' ', p.Arms.Select(a => a.ErrorsByAxis[0])), "high bit (color) predictive");
    Equal("194 379 386", string.Join(' ', p.Arms.Select(a => a.ErrorsByAxis[1])), "low bit (shape) predictive");
    Equal(p.Total, s.Step(StudySession.Confirmation).Completed, "a finished panel does not run further");
});

Test("study: one history up close shows the isolation the study claims and a verified divergence", () =>
{
    var s = Confirmation();
    // History 002: the low bit (shape) predicts, the stratum where the learned byte matters early.
    var d = s.Detail(StudySession.Confirmation, 1);
    Equal(true, d.Result.MatchesArchive, "the detailed run is the archived run too");
    Equal(4, d.Sources.First(r => r.Arm == "A+B").Tasks.Length, "four source tasks");
    Equal(12, d.Sources[0].Tasks[0].Cards.Length, "twelve cards each");
    var a = d.Targets.First(t => t.Arm == "A");
    var b = d.Targets.First(t => t.Arm == "B");
    var c = d.Targets.First(t => t.Arm == "C");
    Equal(d.Result.AcquiredRegulator, a.Tasks[0].Cards[0].RegulatorBefore, "A starts every target task with the learned byte");
    Equal(0, b.Tasks[0].Cards[0].RegulatorBefore, "B starts with it reset");
    for (int k = 0; k < 4; k++)
    {
        Equal(8, a.Tasks[k].Cards.Length, "eight cards per target task");
        Equal(d.Result.AcquiredRegulator, a.Tasks[k].Cards[0].RegulatorBefore, $"A's byte at the start of task {k}");
        Equal(0, a.Tasks[k].Cards[0].Prediction, $"task {k}: the first prediction carries no polarity");
        Equal((a.Tasks[k].Cards[0].Prediction, a.Tasks[k].Cards[0].Prediction), (b.Tasks[k].Cards[0].Prediction, c.Tasks[k].Cards[0].Prediction), $"task {k}: identical first predictions");
        for (int i = 0; i < 8; i++)
            Equal((a.Tasks[k].Cards[i].Cue, a.Tasks[k].Cards[i].Outcome), (b.Tasks[k].Cards[i].Cue, b.Tasks[k].Cards[i].Outcome), "same cards and answers");
    }
    Equal(d.Result.Arms[0].Errors, a.Tasks.Sum(t => t.Cards.Count(x => !x.Correct)), "card-level errors add up to the summary");

    var div = d.FirstDivergence ?? throw new Exception("history 002 has an A/B divergence");
    var ca = a.Tasks[div.Task].Cards[div.Position];
    var cb = b.Tasks[div.Task].Cards[div.Position];
    Equal(string.Join(',', ca.Votes), string.Join(',', cb.Votes), "equal votes at the divergence");
    Equal(true, ca.RegulatorBefore != cb.RegulatorBefore, "different bytes at the divergence");
    var ta = s.Trace(a.Key, div.Task, div.Position);
    var tb = s.Trace(b.Key, div.Task, div.Position);
    Equal((true, true), (ta.Verified, tb.Verified), "both replays verified");
    Equal((ca.Cue, ca.Cue), (ta.Input, tb.Input), "both replay the same card");
    Equal((ca.RegulatorBefore & 255, cb.RegulatorBefore & 255), (ta.RamBefore[0], tb.RamBefore[0]), "RAM[0] differs, read from the recording");
    Equal(true, s.Trace(c.Key, div.Task, div.Position).Verified, "the fixed rule's decision replays too");
    Equal(true, s.Trace(d.Sources[0].Key, 3, 11).Verified, "and a source-phase card");
});

Test("study: a seed the study never saw runs end to end and is not compared", () =>
{
    var s = Confirmation();
    var one = s.Fresh("my own seed", 1, false);
    var two = s.Fresh("my own seed", 1, false);
    Equal<bool?>(null, one.Result.MatchesArchive, "nothing to compare with");
    Equal(string.Join(',', one.Result.Arms.Select(x => x.Errors)), string.Join(',', two.Result.Arms.Select(x => x.Errors)), "deterministic");
    Equal(true, s.Fresh("another", 0, true).Targets[0].Tasks[0].Axis == 1, "mismatch switches the target feature");
    Throws("bad-seed", () => s.Fresh("", 0, false));
});

Test("study: the development round's mismatched histories reproduce their archived lines", () =>
{
    var s = new StudySession();
    s.LoadDevelopment(StudyFile("plans/round1.json"), StudyFile("runs/round1/histories.jsonl"));
    var clock = System.Diagnostics.Stopwatch.StartNew();
    PanelProgress p;
    do p = s.Step(StudySession.Development); while (p.Completed < p.Total);
    Console.WriteLine($"     ({p.Total} development histories in {clock.Elapsed.TotalSeconds:F1} s natively)");
    Equal(12, p.Total, "twelve mismatched histories");
    Equal(12, p.Matching, "every line matches its archived line");
    Equal(true, p.Reproduced, "reproduced");
    string Pct(ArmTotals t) => (100.0 * t.Errors / t.N).ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
    Equal("33.59 16.15 15.89", string.Join(' ', p.Arms.Select(Pct)), "target error: keep, reset, fixed");

    // Opening one of them shows only the three arms' learners, although all eleven configurations ran.
    foreach (int position in Enumerable.Range(0, 12))
    {
        var d = s.Detail(StudySession.Development, position);
        Equal(true, d.Result.MatchesArchive, $"development history {position} reruns as archived");
        Equal("A+B C", string.Join(' ', d.Sources.Select(x => x.Arm)), "two source runs");
        Equal(true, d.Targets[0].Tasks[0].Axis != d.Sources[0].Tasks[0].Axis, "the predictive feature changed");
        if (d.FirstDivergence is { } div)
            Equal(true, s.Trace(d.Targets[0].Key, div.Task, div.Position).Verified, "the divergence replays");
    }
});

Test("study: a registered work ceiling stops a history instead of being skipped", () =>
{
    var plan = System.Text.Json.JsonSerializer.Deserialize<Anam.L2L.StudyPlan>(StudyFile("plans/confirmation-v1.json"), Anam.L2L.StudyPlan.Json)!;
    var low = new Anam.L2L.StudyPlan { Panel = plan.Panel, Histories = plan.Histories, Configurations = plan.Configurations, InstructionCap = 1000 };
    try
    {
        new Anam.L2L.HistoryRunner(low, low.Histories[0], new Anam.L2L.EvidenceWriter(false)).Run();
        throw new Exception("expected the ceiling to stop the run");
    }
    catch (InvalidDataException e) { Equal(true, e.Message.Contains("ceiling", StringComparison.Ordinal), $"message: {e.Message}"); }
});

// ---- Pip's Cookie Orders -----------------------------------------------------------------------------------

// Teaches one order the way a visitor would: say Wrong until the box is right, then Right. Returns the edits.
List<EditRecord> TeachOrder(CookieSession s, string verb, int quantity, int tray)
{
    var v = s.Give(verb, quantity, tray);
    var made = new List<EditRecord>();
    while (true)
    {
        var o = v.Order!;
        var last = o.Attempts[^1];
        v = s.Verdict(o.Id, last.N, last.Output == o.Expected);
        var edit = v.Edits[^1];
        if (edit.Outcome != "approved") made.Add(edit);
        if (v.Order!.Status != "waiting") return made;
    }
}

CookieSession Trained(int addToken = 1, bool addFirst = true)
{
    var s = new CookieSession(addToken);
    foreach (var verb in addFirst ? new[] { "add", "take" } : new[] { "take", "add" }) TeachOrder(s, verb, 3, 8);
    return s;
}

Test("cookies: the builder reproduces the 157-byte reference fixture, and the verifier accepts every variant", () =>
{
    Equal(CookieProgram.ReferenceHex, Convert.ToHexString(CookieProgram.Factory), "factory bytes");
    Equal(157, CookieProgram.Factory.Length, "length");
    Equal("000000 000000", Convert.ToHexString(CookieProgram.Factory, 55, 3) + " " + Convert.ToHexString(CookieProgram.Factory, 49, 3), "both slots blank");
    foreach (var a in Enum.GetValues<SlotOp>())
        foreach (var b in Enum.GetValues<SlotOp>())
            Equal((a, b), CookieProgram.Slots(CookieProgram.WithSlots(a, b)), $"slots {a}/{b} round-trip");
    var diff = Enumerable.Range(0, 157).Where(i => CookieProgram.Factory[i] != CookieProgram.OneSlot[i]).ToArray();
    Equal("45 46 47 91 92 93 132 133 134", string.Join(' ', diff), "the one-page control differs only in three jumps (each JZ becomes JMP and a NOP)");
    var bad = CookieProgram.Factory.ToArray(); bad[12] = 0;
    try { CookieProgram.Slots(bad); throw new Exception("accepted a changed byte outside the slots"); } catch (InvalidOperationException) { }
    bad = CookieProgram.WithSlots(SlotOp.Add, SlotOp.Blank); bad[57] = 2;
    try { CookieProgram.Slots(bad); throw new Exception("accepted an unknown slot encoding"); } catch (InvalidOperationException) { }
});

Test("cookies: the guided lesson writes three commits, exactly as the brief records them", () =>
{
    var s = new CookieSession(1);
    var v = s.Give("add", 3, 8);
    Equal(8, v.Order!.Attempts[0].Output, "Add 3 on 8 before any lesson");
    Equal("verdict", v.Guide, "waiting for a verdict");
    v = s.Verdict(1, 1, right: false);
    var e1 = v.Edits[^1];
    Equal("replaced", e1.Outcome, "first rejection");
    Equal("131 147 151 155", $"{e1.BeginPc} {e1.Patches[0].Pc} {e1.Patches[1].Pc} {e1.CommitPc}", "BEGIN, PATCH, PATCH, COMMIT");
    Equal("55 57", $"{e1.Patches[0].Address} {e1.Patches[1].Address}", "patched offsets");
    Equal("000000 040001 040001", $"{e1.OldBytes} {e1.ProposedBytes} {e1.CommittedBytes}", "slot bytes");
    Equal("55 57", string.Join(' ', e1.ChangedAddresses), "changed addresses");
    var peek = ((dynamic)s.Inspect(e1.ActivationId)).reconstruction;
    Equal(true, (bool)peek.Verified, "the rejection's path reconstructs");
    Equal(true, ((IEnumerable<ReplayStep>)peek.Steps).Any(x => x.Pc == 102 && x.Text == "PEEK R3 @55"), "PEEK at 102 reads byte 55");
    Equal(11, v.Order!.Attempts[1].Output, "the visible retry adds");
    Equal(true, v.Order.Attempts[1].Retry, "marked as a retry");
    v = s.Verdict(1, 2, right: true);
    Equal("approved", v.Edits[^1].Outcome, "approval");
    Equal(v.Edits[^1].ProgramBefore, v.Edits[^1].ProgramAfter, "approval writes nothing");

    v = s.Give("take", 3, 8);
    Equal(8, v.Order!.Attempts[0].Output, "Take away 3 on 8 before its lesson");
    var addPage = v.Pages[0];
    v = s.Verdict(2, 1, false);
    var e2 = v.Edits[^1];
    Equal("136 140 49", $"{e2.Patches[0].Pc} {e2.Patches[1].Pc} {e2.Slot}", "the other page's PATCHes");
    Equal(true, ((IEnumerable<ReplayStep>)((dynamic)s.Inspect(e2.ActivationId)).reconstruction.Steps).Any(x => x.Pc == 95), "PEEK at 95");
    Equal(11, v.Order!.Attempts[1].Output, "an unsuccessful edit is a real result");
    Equal(addPage.Bytes + addPage.Op, v.Pages[0].Bytes + v.Pages[0].Op, "the Add page stays as it was");
    v = s.Verdict(2, 2, false);
    var e3 = v.Edits[^1];
    Equal("040001 050001 050001", $"{e3.OldBytes} {e3.ProposedBytes} {e3.CommittedBytes}", "ADD replaced by SUB");
    Equal("49", string.Join(' ', e3.ChangedAddresses), "only the opcode byte changed");
    Equal("51 1 1", $"{e3.Patches[1].Address} {e3.Patches[1].Before} {e3.Patches[1].After}", "byte 51 was written with the value it already had");
    Equal(1, v.Pages[1].History.Count, "the incorrect line is struck through");
    Equal(5, v.Order!.Attempts[2].Output, "the next box contains 5");
    v = s.Verdict(2, 3, true);
    Equal("ready", v.Guide, "both pages learned");
    Equal(3, v.Counters.Commits, "three changed commits");
    Equal(3L, v.Counters.ProgramWrites, "the machine counted three program writes");
    Equal(157, v.Program.Length / 2, "length stays 157");
    Equal("49 51 55 57", string.Join(' ', v.ChangedFromFactory), "four bytes differ from factory");
    foreach (var a in s.Robot.Activations)
    {
        CookieProgram.Slots(a.ProgramAfter);
        Equal(true, CookieReplay.Rebuild(a).Verified, $"activation {a.Id} ({a.Kind}) reconstructs");
    }
    Equal(true, v.HasCheckpoint, "a checkpoint once both orders are learned");
});

Test("cookies: both encodings and both lesson orders learn the same two pages, and edits stay on their page", () =>
{
    foreach (int addToken in new[] { 1, 2 })
        foreach (bool addFirst in new[] { true, false })
        {
            var s = new CookieSession(addToken);
            foreach (var verb in addFirst ? new[] { "add", "take" } : new[] { "take", "add" })
            {
                var otherBefore = s.View().Pages.Single(p => p.Verb != verb);
                foreach (var edit in TeachOrder(s, verb, 3, 8))
                    Equal(true, edit.ChangedAddresses.All(x => x >= edit.Slot && x < edit.Slot + 3), "only the addressed slot changes");
                var otherAfter = s.View().Pages.Single(p => p.Verb != verb);
                Equal(otherBefore.Bytes, otherAfter.Bytes, "the other page survives");
            }
            var v = s.View();
            Equal("add subtract", $"{v.Pages[0].Op} {v.Pages[1].Op}", $"pages, Add on token {addToken}, add first {addFirst}");
            Equal(addToken, v.Pages[0].Token, "the moon badge's token");
            Equal(addToken == 1 ? 55 : 49, v.Pages[0].Slot, "the moon page's slot");
        }
});

Test("cookies: trained Pip serves 70 unseen orders in order and shuffled, with no feedback and no writes", () =>
{
    foreach (int addToken in new[] { 1, 2 })
        foreach (bool addFirst in new[] { true, false })
        {
            var s = Trained(addToken, addFirst);
            var before = s.Robot.Program;
            long writes = s.Robot.Machine.GetStatistics().ProgramWrites;
            int verdicts = s.View().Counters.Verdicts;
            var orders = (from verb in new[] { Verb.Add, Verb.Take } from q in Enumerable.Range(1, 5) from t in Enumerable.Range(5, 7) select (verb, q, t)).ToList();
            foreach (var pass in new[] { orders, orders.OrderBy(_ => Random.Shared.Next()).ToList() })
            {
                int right = 0;
                foreach (var (verb, q, t) in pass)
                {
                    var (output, _) = CookieSession.Serve(s.Robot, s.TokenOf(verb), q, t);
                    if (output == (verb == Verb.Add ? t + q : t - q)) right++;
                }
                Equal(70, right, $"first attempts, Add on token {addToken}");
            }
            Equal(0, CookieSession.Serve(s.Robot, s.TokenOf(Verb.Take), 5, 5).Output, "Take away 5 on 5 packs nothing");
            Equal(verdicts, s.View().Counters.Verdicts, "no feedback");
            Equal(writes, s.Robot.Machine.GetStatistics().ProgramWrites, "no writes");
            Equal(Convert.ToHexString(before), Convert.ToHexString(s.Robot.Program), "byte-identical code");
        }
});

Test("cookies: running the counter serves the shift 6/6 and refuses teaching until it ends", () =>
{
    var s = Trained();
    var v = s.StartService();
    Equal("service", v.Mode, "service mode");
    Throws("service", () => s.Give("add", 3, 8));
    Throws("service", () => s.Verdict(2, 3, false));
    for (int i = 0; i < 6; i++) v = s.ServeNext();
    Equal("14 8 11 7 5 10", string.Join(' ', v.Service!.Queue.Select(c => c.Output)), "boxes");
    Equal("6 0 0 True True", $"{v.Service.FirstTry} {v.Service.Corrections} {v.Service.Edits} {v.Service.ProgramUnchanged} {v.Service.Done}", "first try, corrections, edits");
    Throws("service-done", () => s.ServeNext());
    v = s.EndService();
    Equal("teach", v.Mode, "back to teaching");
    Equal("add subtract", $"{v.Pages[0].Op} {v.Pages[1].Op}", "nothing was erased");

    var half = new CookieSession();
    TeachOrder(half, "add", 3, 8);
    half.StartService();
    for (int i = 0; i < 6; i++) half.ServeNext();
    var hv = half.View().Service!;
    Equal("3 0 0", $"{hv.FirstTry} {hv.Corrections} {hv.Edits}", "a partly trained Pip shows his misses and stays as he is");
});

Test("cookies: a one-page robot cannot keep both orders; Pip's two pages can", () =>
{
    Throws("no-checkpoint", () => CookieLab.Run(new CookieSession(), "erase"));
    var r = CookieLab.Run(Trained(), "one-page");
    Equal(true, r.Verified, "checks pass");
    var one = r.Robots[0].Steps.Where(x => x.Kind == "order").ToArray();
    Equal("8 11 11 5 8 8", string.Join(' ', one.Select(x => x.Output)), "one page: lesson, then Add 3 forgotten");
    Equal("False True", $"{one[^2].Correct} {one[^1].Correct}", "Add 3 on 11 fails after learning Take away");
    Equal("14 8", string.Join(' ', r.Robots[1].Steps.Select(x => x.Output)), "two pages keep both");
});

Test("cookies: the lab finds the habit in the program, not in memory", () =>
{
    var s = Trained();
    string Boxes(LabRobot robot) => string.Join(' ', robot.Steps.Where(x => x.Kind == "order").Select(x => x.Output));
    var erase = CookieLab.Run(s, "erase");
    Equal(true, erase.Verified, "erase verified");
    Equal("14 8", Boxes(erase.Robots[0]), "erased memory, learned code");
    var restore = CookieLab.Run(s, "restore");
    Equal(true, restore.Verified, "restore verified (RAM equal byte for byte)");
    Equal("11 11", Boxes(restore.Robots[0]), "original code, kept memory");
    var locked = CookieLab.Run(s, "lock");
    Equal(true, locked.Verified, "lock verified");
    Equal("8 11|8 8|14 8 11 7 5 10", string.Join('|', locked.Robots.Select(Boxes)), "unlocked, locked, trained and locked");
    Equal("6/6 0/6", string.Join(' ', CookieLab.Run(s, "mia").Robots.Select(x => $"{x.FirstTry}/{x.Orders}")), "Mia with the book, Mia without");
    Equal(s.Robot.Program.Length, CookieProgram.Factory.Length, "the visitor's Pip is untouched");
    Throws("bad-experiment", () => CookieLab.Run(s, "nope"));
});

Test("cookies: flipping what the badges mean, with the machine unchanged, makes every order fail", () =>
{
    var s = Trained();
    int right = 0;
    foreach (var (verb, q, t) in CookieSession.Shift)
    {
        int flipped = 3 - s.TokenOf(verb);   // the customer now means the other operation by this badge
        if (CookieSession.Serve(s.Robot, flipped, q, t).Output == (verb == Verb.Add ? t + q : t - q)) right++;
    }
    Equal(0, right, "the learned policy fails until retaught");
});

Test("cookies: misleading verdicts are kept, and the search ends in an explained stop", () =>
{
    var s = new CookieSession();
    var v = s.Give("add", 3, 8);
    v = s.Verdict(1, 1, right: true);                 // approves a wrong box
    Equal("blank", v.Pages[0].Op, "approval cannot write a correct line");
    Equal(true, v.Pages[0].Confirmed, "the verdict is kept as given");
    Equal(8, s.Give("add", 3, 8).Order!.Attempts[0].Output, "the mistake shows on the next order");
    s.SetAside();

    var x = new CookieSession();
    x.Give("add", 3, 8);
    x.Verdict(1, 1, false);                            // blank -> ADD, retry 11
    x.Verdict(1, 2, false);                            // ADD -> SUB, retry 5
    v = x.Verdict(1, 3, false);                        // SUB: nothing left to try
    Equal("exhausted", v.Edits[^1].Outcome, "the search is exhausted");
    Equal("exhausted", v.Guide, "explained");
    Equal(3, v.Order!.Attempts.Count, "no retry after the last candidate");
    Equal("Nothing left to try", v.Pages[0].Margin!.Note, "margin note");
    Equal(2, v.Counters.Commits, "no third commit");
    Throws("no-order", () => x.Verdict(1, 3, false));
});

Test("cookies: broken input, crossed verdicts and bad books are refused", () =>
{
    var s = new CookieSession();
    Throws("bad-order", () => s.Give("multiply", 3, 8));
    Throws("bad-quantity", () => s.Give("add", 0, 8));
    Throws("bad-quantity", () => s.Give("add", 6, 8));
    Throws("bad-tray", () => s.Give("add", 3, 4));
    Throws("bad-tray", () => s.Give("add", 3, 12));
    Throws("no-order", () => s.Verdict(1, 1, true));
    Throws("bad-mapping", () => new CookieSession(3));
    Equal(0, s.View().Counters.Orders, "nothing reached the machine");
    Equal(0, s.Robot.Activations.Count, "no activation");
    s.Give("add", 3, 8);
    Throws("verdict-pending", () => s.Give("take", 3, 8));
    Throws("crossed", () => s.Verdict(1, 2, true));
    Throws("crossed", () => s.Verdict(2, 1, true));
    Throws("verdict-pending", () => s.StartService());
    Throws("verdict-pending", () => s.SaveBook());
    s.Verdict(1, 1, false);
    Throws("crossed", () => s.Verdict(1, 1, false));   // a duplicate tap on the first box
    s.SetAside();
    Throws("no-order", () => s.SetAside());
    Equal(0, s.Robot.Ram[CookieProgram.Phase], "no order is ever half delivered");

    var t = Trained();
    var book = t.SaveBook();
    var opened = CookieSession.OpenBook(book);
    var ov = opened.View();
    Equal("add subtract True True", $"{ov.Pages[0].Op} {ov.Pages[1].Op} {ov.Pages[0].Confirmed} {ov.Pages[1].Confirmed}", "the book reopens");
    Equal(true, opened.Robot.Ram.All(b => b == 0), "the next shift starts with empty memory");
    Equal(true, ov.HasCheckpoint, "a reopened trained book can start experiments");
    Equal(14, opened.Give("add", 3, 11).Order!.Attempts[0].Output, "and Pip still knows Add");
    foreach (var bad in new[]
    {
        "", "not json", "[]", book.Replace("\"version\":1", "\"version\":2"), book.Replace("\"add\"", "\"multiply\""),
        book.Replace("cookie-orders-v1:", "cookie-orders-v0:"), book.Replace("\"addToken\":1", "\"addToken\":3"),
        book.Replace("}", ",\"program\":\"0D\"}"), book.Replace("\"addToken\":1,", ""), book.Replace("\"version\":1", "\"version\":\"1\""),
    })
        Throws("bad-book", () => CookieSession.OpenBook(bad));
});

Test("cookies: a new day keeps the program and clears memory; a reconstruction that disagrees is withheld", () =>
{
    var s = Trained();
    var program = s.Robot.Program;
    var v = s.NewDay();
    Equal(Convert.ToHexString(program), v.Program, "same program");
    Equal("0 0 0 0", string.Join(' ', v.Ram), "empty memory");
    Equal("new day", v.Installs[^1].What[..7].ToLowerInvariant(), "an external installation, listed apart from edits");
    Equal(3, v.Edits.Count(e => e.Outcome == "replaced"), "the edit history stays");

    var a = s.Robot.Activations.First(x => x.Kind == "verdict" && x.Input == 0);
    Equal(true, CookieReplay.Rebuild(a).Verified, "the real record reconstructs");
    var tampered = a with { RamAfter = a.RamAfter.Select((b, i) => i == 9 ? (byte)1 : b).ToArray() };
    Equal(false, CookieReplay.Rebuild(tampered).Verified, "a mismatched RAM fails closed");
    Equal(false, CookieReplay.Rebuild(a with { Instructions = a.Instructions + 1 }).Verified, "a mismatched count fails closed");
    Equal(0, CookieReplay.Rebuild(tampered).Steps.Count, "no steps are shown");
});

Test("cookies: each page points at the activation that packed its box, and follows the shift", () =>
{
    var s = Trained();                                   // ends with Take away 3 on 8 -> 5
    var v = s.StartService();
    v = s.ServeNext();
    Equal("add", v.Pages.Single(p => p.Opened).Verb, "customer 1 lights the moon page");
    v = s.ServeNext();
    Equal("take", v.Pages.Single(p => p.Opened).Verb, "customer 2 lights the leaf page");
    v = s.EndService();
    var leaf = v.Pages.Single(p => p.Verb == "take").LastRun!;
    Equal("11 3 8", $"{leaf.Tray} {leaf.Quantity} {leaf.Output}", "the leaf page shows customer 2's box");
    var rec = (Reconstruction)((dynamic)s.Inspect(leaf.ActivationId)).reconstruction;
    Equal(true, rec.Verified, "its trace reconstructs");
    Equal(true, rec.Steps.Any(x => x.Did == "R0 ← 11 − 3 = 8"), "and shows 11 − 3 = 8 after the shift closed");
});

Test("cookies: lab conclusions follow the results, not the checks", () =>
{
    CookieSession Book(Action<CookieSession> teach) { var s = new CookieSession(); teach(s); return s; }
    void Answer(CookieSession s, params bool[] verdicts) { int n = 0; foreach (var r in verdicts) s.Verdict(s.View().Order!.Id, ++n, r); }
    var reversed = Book(s => { s.Give("add", 3, 8); Answer(s, false, false, true); s.Give("take", 3, 8); Answer(s, false, true); });
    var twoAdd = Book(s => { s.Give("add", 3, 8); Answer(s, false, true); s.Give("take", 3, 8); Answer(s, false, true); });
    var right = Trained();
    var cases = new[] { (reversed, "0/2"), (twoAdd, "1/2"), (right, "2/2") };
    foreach (var (s, score) in cases)
    {
        var r = CookieLab.Run(s, "erase");
        Equal(true, r.Verified, $"the {score} intervention is verified");
        Equal(score, $"{r.Robots[0].FirstTry}/{r.Robots[0].Orders}", "score");
        Equal(score == "2/2", r.Conclusion!.Contains("still knew how to fill", StringComparison.Ordinal), $"only a correct book claims success: {r.Conclusion}");
        foreach (var name in CookieLab.Names) Equal(false, string.IsNullOrEmpty(CookieLab.Run(s, name).Conclusion), $"{name} has a conclusion");
    }
    Equal(true, CookieLab.Run(reversed, "mia").Conclusion!.Contains("mistakes included", StringComparison.Ordinal), "Mia inherits the mistakes");
    Equal("subtract add", $"{reversed.View().Pages[0].Op} {reversed.View().Pages[1].Op}", "the visitor's approvals are kept");
});

// ── Teach Anam to Draw ─────────────────────────────────────────────────────────────────────────────────────

List<int> Lesson(DrawingSession s, string picture, int wrongs)
{
    var counts = new List<int>();
    var v = s.Show(picture);
    counts.Add(v.Lesson!.Attempts[^1].Matches);
    for (int k = 0; k < wrongs; k++) { v = s.Verdict(v.Lesson!.Attempts.Count, false); counts.Add(v.Lesson!.Attempts[^1].Matches); }
    return counts;
}
string Counts(IEnumerable<int> c) => string.Join(",", c);

Test("drawing: the controller builder reproduces the brief's 100 bytes, and the source map names its locations", () =>
{
    Equal(DrawingProgram.ReferenceHex, Convert.ToHexString(DrawingProgram.Controller), "controller bytes");
    Equal(100, DrawingProgram.Controller.Length, "length");
    new Anam.Engine.BytecodeVerifier().Verify(DrawingProgram.Controller);
    var lines = DrawingProgram.ControllerListing();
    Equal(33, lines.Count, "instructions");
    Equal("wrong", lines.Single(l => l.Pc == 49).Label, "label at 49");
    Equal("command", lines.Single(l => l.Pc == DrawingProgram.CommandPc).Label, "label at 88");
    Equal("JZ R1 command @88", lines.Single(l => l.Pc == DrawingProgram.BranchPc).Text, "branch at 58");
    Equal("STI RAM[R0] R2", lines.Single(l => l.Pc == DrawingProgram.StorePc).Text, "store at 85");
    Equal("SEND R2", lines.Single(l => l.Pc == DrawingProgram.SendPc).Text, "send at 97");
    Equal(true, lines.All(l => l.Plain.Length > 0), "every line has a plain reading");
    Equal("010009000D", Convert.ToHexString(DrawingProgram.Relay), "relay: READ, SEND, HALT");
    Equal(true, DrawingProgram.Controller.Contains((byte)0x21) && DrawingProgram.Controller.Contains((byte)0x22), "indirect load and store");
});

Test("drawing: motor tables, network sizes and the machine profile", () =>
{
    var t = DrawingProgram.MotorTables(64, 173);
    Equal("0,2,3,1", string.Join(",", t[9]), "B2: off, yellow, green, red");
    Equal("1,3,2,0", string.Join(",", t[18]), "C3: red, green, yellow, off");
    Equal("B2 C3 AF32", $"{DrawingProgram.CellName(9, 8)} {DrawingProgram.CellName(18, 8)} {DrawingProgram.CellName(1023, 32)}", "cell names");
    foreach (var (side, neurons, with, without) in new[] { (8, 193, 256, 192), (16, 769, 1024, 768), (32, 3073, 4096, 3072) })
    {
        var a = new DrawingNetwork(side, true, 173, audited: false);
        var b = new DrawingNetwork(side, false, 173, audited: false);
        Equal($"{neurons} {with} {without}", $"{a.Machine.Options.NeuronCount} {a.Wires} {b.Wires}", $"{side} × {side}");
        Equal(neurons, a.Machine.GetStatistics().ProgrammedNeurons, "every neuron programmed");
        var o = a.Machine.Options;
        Equal(true, o.DecayPerTick == 0 && o.ReinforcementPerSpike == 0 && !o.StructuralPlasticityEnabled && !o.SelfModificationEnabled
            && !o.LocalPlasticityV1 && !o.SpikeProtocolV2 && o.FrozenProgramsAndSynapses, "fixed synapses, no plasticity, legacy delivery");
        Equal($"{4 * side * side + 8} {2 * side * side + 8} 128", $"{o.MaximumSynapses} {o.MaximumPendingEvents} {o.InstructionBudget}", "capacities");
        Equal(true, a.Machine.Core.IsFrozen, "Core frozen");
    }
});

Test("drawing: one shared Wrong; B2 tries button 2 and C3 keeps button 1, exactly as recorded", () =>
{
    var s = new DrawingSession();
    var v = s.Show(DrawingProgram.Heart);
    Equal(18, v.Lesson!.Attempts[0].Matches, "first drawing");
    var f0 = s.Follow("live", 0, 9, 18);
    Equal("1 0 1 1", $"{f0.A.Target} {f0.A.LightAfter} {f0.B.Target} {f0.B.LightAfter}", "both want red; B2 shows off, C3 red");
    Equal("1 2", $"{f0.A.SeenStored} {f0.B.SeenStored}", "RAM[5]: 1 off, 2 red");
    v = s.Verdict(1, false);
    var f = s.Follow("live", 0, 9, 18);
    Equal(9, f.SharedVerdict, "one Wrong");
    Equal(64, f.VerdictRecipients, "it reached every controller");
    Equal("wrong wrong", $"{f.A.Heard} {f.B.Heard}", "both heard it");
    Equal("try 0 1 2 2", $"{f.A.Decision} {f.A.EntryBefore} {f.A.EntryAfter} {f.A.Button} {f.A.SeenAfter}", "B2: try button 2, sees yellow");
    Equal("keep 0 0 1 1", $"{f.B.Decision} {f.B.EntryBefore} {f.B.EntryAfter} {f.B.Button} {f.B.SeenAfter}", "C3: keep button 1, sees red");
    Equal("3 2", $"{f.A.SeenStored} {f.B.SeenStored}", "RAM[5]: 3 yellow, 2 red");
    Equal(true, f.A.Verified && f.B.Verified, "both verified");

    var b2 = s.Inspect("live", 0, 9);
    var c3 = s.Inspect("live", 0, 18);
    var b2Steps = b2.Events.Single(e => e.Role == "controller" && e.Input == 9).Steps;
    var c3Steps = c3.Events.Single(e => e.Role == "controller" && e.Input == 9).Steps;
    Equal("R1 ← 1 − 2 = 255 (wraps around)", b2Steps.Single(x => x.Pc == DrawingProgram.ComparePc).Did, "B2 compare");
    Equal("R1 ← 2 − 2 = 0", c3Steps.Single(x => x.Pc == DrawingProgram.ComparePc).Did, "C3 compare");
    Equal("R1 is 255: continue to @62", b2Steps.Single(x => x.Pc == DrawingProgram.BranchPc).Did, "B2 continues to 62");
    Equal("R1 is 0: jump to command @88", c3Steps.Single(x => x.Pc == DrawingProgram.BranchPc).Did, "C3 jumps to 88");
    Equal("RAM[2] ← 1 (was 0)", b2Steps.Single(x => x.Pc == DrawingProgram.StorePc).Did, "B2 stores at 85");
    Equal(false, c3Steps.Any(x => x.Pc == DrawingProgram.StorePc), "C3 has no store at 85");
    Equal("send 2 send 1", $"{b2Steps.Single(x => x.Pc == DrawingProgram.SendPc).Did} {c3Steps.Single(x => x.Pc == DrawingProgram.SendPc).Did}", "commands at 97");
    Equal(true, b2.Verified && c3.Verified && b2.ProgramsUnchanged, "verified, programs unchanged");
    Equal("Reconstructed from the recording", b2.Label, "labeled");

    v = s.Verdict(2, false); v = s.Verdict(3, false);
    Equal("18,34,52,64", Counts(v.Lesson!.Attempts.Select(a => a.Matches)), "counts");
    var tried = s.Follow("live", 0, 9, 18).A.Tried.Select(x => $"{x.Button}:{x.Color}");
    Equal("1:0,2:2,3:3,4:1", string.Join(",", tried), "B2 tried off, yellow, green, then red");
});

Test("drawing: without sight, every controller advances; the comparison changes only the return wires", () =>
{
    var blind = new DrawingSession(8, sight: false);
    Equal("18,16,18,12", Counts(Lesson(blind, DrawingProgram.Heart, 3)), "blind counts");
    var s = new DrawingSession();
    s.Show(DrawingProgram.Heart);
    var c = s.Compare("three-wrong");
    Equal("18,34,52,64", Counts(c.Attempts.Select(a => a.SightedMatches)), "sighted replay");
    Equal("18,16,18,12", Counts(c.Attempts.Select(a => a.BlindMatches)), "blind replay");
    Equal(true, c.Verified, string.Join("; ", c.Checks.Where(k => !k.Passed).Select(k => k.Label)));
    Equal(0L, c.BlindReturnEvents, "no delivered return events");
    Equal("A preset replay: three rejections", c.Label, "labeled as a replay");
    var f = s.Follow("blind", 0, 9, 18);
    Equal("try try", $"{f.A.Decision} {f.B.Decision}", "both advance without sight");
    Equal(false, f.A.ReturnWire, "no return wire");
    Equal(true, f.A.SeenAfter is null && f.A.Verified, "nothing seen, verified");
    Equal(1, s.View().Lesson!.Attempts.Count, "the visitor's lesson is untouched");
    s.Verdict(1, false);
    var yours = s.Compare("yours");
    Equal("A replay of your recorded verdicts from lesson 1", yours.Label, "your verdicts");
    Equal("18,34|18,16", $"{Counts(yours.Attempts.Select(a => a.SightedMatches))}|{Counts(yours.Attempts.Select(a => a.BlindMatches))}", "one Wrong replayed");
});

Test("drawing: approving the first attempt changes nothing", () =>
{
    var s = new DrawingSession();
    s.Show(DrawingProgram.Heart);
    var v = s.Verdict(1, true);
    Equal(18, v.Lesson!.Attempts.Single().Matches, "still 18/64");
    Equal(true, v.Lesson.Approved, "approved");
    var f = s.Follow("live", 0, 9, 18);
    Equal("quiet quiet", $"{f.A.Decision} {f.B.Decision}", "no decision");
    Equal(true, f.A.Button is null && f.B.Button is null, "no motor command");
    Equal(0L, v.Rounds[^1].Delivered - 1 - 64, "one relay event and 64 controller events, nothing else");
    var i = s.Inspect("live", 0, 9);
    Equal(i.RamBefore, i.RamAfter, "no learned write");
    Throws("decided", () => s.Verdict(1, false));
});

Test("drawing: the follow view counts lights that already matched, so a Wrong on a perfect board blames no one", () =>
{
    var s = new DrawingSession();
    s.Show(DrawingProgram.Heart);
    var round2 = s.Verdict(1, false);
    // A partial match: C3 and another light that was already right both keep their buttons.
    var first = round2.Lessons[0].Attempts[0].Board;
    int other = Enumerable.Range(0, 64).First(i => i != 18 && first[i] == DrawingProgram.Heart[i]);
    var partial = s.Follow("live", 0, 18, other);
    Equal("keep keep", $"{partial.A.Decision} {partial.B.Decision}", "both already-correct lights keep");
    Equal("18 64", $"{partial.MatchedBefore} {partial.Pixels}", "18 of 64 matched before this Wrong");
    s.Verdict(2, false);
    var done = s.Verdict(3, false);
    Equal(64, done.Lessons[0].Attempts[^1].Matches, "the heart is perfect");
    var extra = s.Verdict(4, false);
    var perfect = s.Follow("live", 0, 9, 18);
    Equal("keep keep", $"{perfect.A.Decision} {perfect.B.Decision}", "both keep on a perfect board");
    Equal(64, perfect.MatchedBefore, "every light already matched before the extra Wrong");
    Equal(64, extra.Lessons[0].Attempts[^1].Matches, "the board stays perfect");
});

Test("drawing: heart, smile, heart", () =>
{
    var s = new DrawingSession();
    Equal("18,34,52,64", Counts(Lesson(s, DrawingProgram.Heart, 3)), "heart");
    s.Verdict(4, true);
    Equal("64", Counts(Lesson(s, DrawingProgram.Heart, 0)), "the same heart again");
    s.Verdict(1, true);
    Equal("29,42,52,64", Counts(Lesson(s, DrawingProgram.Smile, 3)), "smile");
    s.Verdict(4, true);
    var v = s.Show(DrawingProgram.Heart, "Heart");
    Equal(64, v.Lesson!.Attempts[0].Matches, "the heart comes back on the first attempt");
    Equal(64, v.Lesson.KnownCells, "every light had met this color here before");
    Equal(4, v.Lessons.Count, "four lessons");
});

Test("drawing: the counts scale to 16 × 16 and 32 × 32", () =>
{
    foreach (var (side, expected) in new[] { (16, "73,148,197,256"), (32, "260,519,761,1024") })
    {
        var s = new DrawingSession(side);
        Equal(expected, Counts(Lesson(s, DrawingProgram.Scale(DrawingProgram.Heart, side), 3)), $"{side} × {side}");
        var f = s.Follow("live", 0, 0, side * side - 1);
        Equal(true, f.A.Verified && f.B.Verified, "corner lights verified");
    }
});

Test("drawing: evidence integrity, and a corrupted recording is not verified", () =>
{
    var s = new DrawingSession();
    s.Show(DrawingProgram.Heart);
    var v = s.Verdict(1, false);
    var last = v.Rounds[^1];
    Equal("0 0 4", $"{last.PendingAfter} {last.Faults} {last.Ticks}", "queue drained, no faults, four ticks");
    Equal(true, v.Rounds.All(r => r.PendingAfter == 0), "every round drained");
    Equal(true, s.VerifiedWithTamper(0, 9, d => d), "the untouched recording verifies");
    int ctl = 1 + 64 + 9;
    Equal(false, s.VerifiedWithTamper(0, 9, d => d.Select(x => x.Neuron == ctl && x.Input == 9 ? x with { Input = 10 } : x).ToArray()), "a changed verdict byte");
    Equal(false, s.VerifiedWithTamper(0, 9, d => d.Select(x => x.Neuron == ctl && x.Input == 9 ? x with { Instructions = x.Instructions + 1 } : x).ToArray()), "a changed instruction count");
    Equal(false, s.VerifiedWithTamper(0, 9, d => d.Where(x => x.Neuron != 1 + 128 + 9).ToArray()), "a missing motor delivery");
    Equal(false, s.VerifiedWithTamper(0, 9, d => d.Select(x => x.Neuron == 1 + 128 + 9 ? x with { Input = 3 } : x).ToArray()), "a changed button");
    var i = s.Inspect("live", 0, 9);
    Equal(true, i.Events.Any(e => e.Role == "relay") && i.Events.Count(e => e.Role == "controller") == 2, "relay, verdict and observation events");
    Equal(false, s.VerifiedWithTamper(1, 9, d => d.Where(x => x.Neuron != 1 + 9).ToArray()), "a show without the eye's picture");
    Equal(false, s.VerifiedWithTamper(0, 9, d => d.Where(x => x.Neuron != 0 && x.Neuron != ctl).ToArray()), "a Wrong round with the verdict removed");

    // An approval: removing the relay and the controller's row leaves nothing to contradict, so it must still fail.
    s.Verdict(2, true);
    Equal(true, s.VerifiedWithTamper(0, 9, d => d), "the untouched approval verifies");
    Equal(false, s.VerifiedWithTamper(0, 9, d => d.Where(x => x.Neuron != 0 && x.Neuron != ctl).ToArray()), "an approval with the relay and controller rows removed");
    Equal(false, s.VerifiedWithTamper(0, 9, d => d.Where(x => x.Neuron != ctl).ToArray()), "an approval that never reached the controller");
    Equal(false, s.VerifiedWithTamper(0, 9, d => d.Select(x => x.Neuron == 0 ? x with { Input = 9 } : x).ToArray()), "an approval recorded as Wrong at the relay");
});

Test("drawing: unseen pictures, other seeds, blank and solid boards", () =>
{
    var rng = new Random(2026);
    var pictures = new List<string> { new('0', 64), new('1', 64), new('2', 64), new('3', 64) };
    for (int k = 0; k < 12; k++) pictures.Add(new string(Enumerable.Range(0, 64).Select(_ => (char)('0' + rng.Next(4))).ToArray()));
    uint seed = 174;
    foreach (var picture in pictures)
    {
        var chars = picture.ToCharArray();
        var s = new DrawingSession(8, true, seed++);
        var v = s.Show(new string(chars));
        chars[0] = chars[0] == '0' ? '1' : '0';                        // the visitor edits the draft afterwards
        int attempts = 1;
        while (v.Lesson!.Attempts[^1].Matches < 64) { v = s.Verdict(attempts, false); attempts++; if (attempts > 4) break; }
        Equal(64, v.Lesson!.Attempts[^1].Matches, $"learned within four attempts (seed {seed - 1})");
        Equal(picture, v.Lesson.Reference, "the lesson's reference did not change");
    }
});

Test("drawing: refusals leave the machine as it was, and a full record book stops before losing evidence", () =>
{
    var s = new DrawingSession();
    Throws("no-lesson", () => s.Verdict(1, false));
    Throws("no-verdicts", () => s.Compare("yours"));
    Throws("bad-mode", () => s.Compare("other"));
    Throws("bad-picture", () => s.Show(new string('4', 64)));
    Throws("bad-picture", () => s.Show(new string('0', 63)));
    Throws("bad-size", () => new DrawingSession(10));
    s.Show(DrawingProgram.Heart);
    Throws("stale-attempt", () => s.Verdict(2, false));
    s.Verdict(1, false);
    Throws("stale-attempt", () => s.Verdict(1, false));
    Throws("bad-cell", () => s.Follow("live", 0, 64, 0));
    Throws("no-comparison", () => s.Follow("blind", 0, 1, 2));
    var before = s.View().Board;
    Throws("bad-run", () => s.Inspect("other", 0, 0));
    Equal(before, s.View().Board, "unchanged");
    var full = new DrawingSession();
    int shows = 0;
    try { while (shows < 200) { full.Show(DrawingProgram.Heart); shows++; } } catch (PlaygroundRuleException e) when (e.Code == "record-full") { }
    Equal(true, shows is > 20 and < 200, $"stopped after {shows} shows");
    Equal(null, full.View().Fault, "not a fault");
    Equal(new string('-', 0) + full.View().Lesson!.Attempts[0].Board, full.View().Board, "the last complete drawing is kept");
});

Test("drawing: the benchmark protocol runs on its own machines and reports compute time", () =>
{
    var b = new DrawingBenchmark(8, "test");
    b.Episode(173, warmup: true);
    for (uint seed = 173; seed < 176; seed++) Equal(true, b.Episode(seed, warmup: false).Attempts <= 4, "at most four attempts");
    b.Redraws(4, warmup: true);
    var r = b.Redraws(8, warmup: false);
    Equal(true, r.All(x => x.Events == 256 && x.Ticks == 4 && x.Matches == 64), "a redraw is 256 events in four ticks");
    var report = b.Report();
    Equal("3 3 8", $"{report.Episodes!.Count} {report.FirstExposure!.Count} {report.Redraws!.Count}", "counts");
    Equal(false, report.Metadata.Tracing, "untraced");
    Equal(193, report.Metadata.Neurons, "neurons");
});

MotionTests.Run(Test);
SignsTests.Run(Test);
FeedbackTests.Run(Test);
JointsTests.Run(Test);

Console.WriteLine(failures == 0 ? "All playground tests passed." : $"{failures} test(s) failed.");
return failures == 0 ? 0 : 1;
