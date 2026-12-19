using Anam.Playground;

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

Console.WriteLine(failures == 0 ? "All playground tests passed." : $"{failures} test(s) failed.");
return failures == 0 ? 0 : 1;
