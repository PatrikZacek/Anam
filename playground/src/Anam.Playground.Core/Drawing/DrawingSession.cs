using Anam.Engine;

namespace Anam.Playground.Drawing;

public sealed record AttemptView(int N, int Round, string Board, int Matches, string? Verdict);

public sealed record LessonView(int Number, string Name, string Reference, IReadOnlyList<AttemptView> Attempts, bool Approved,
    int KnownCells, int KnownMatched);

public sealed record RoundView(int Number, string Kind, long StartTick, long EndTick, int Ticks, long Delivered, long Transmitted,
    long Instructions, long Faults, int PendingAfter, IReadOnlyList<int> QueueAfterTick, double ComputeMs, double CaptureMs);

public sealed record DrawingView(int Generation, int Side, int Pixels, bool Sight, uint Seed, int Neurons, int Wires,
    string Board, bool Untouched, LessonView? Lesson, IReadOnlyList<LessonView> Lessons, IReadOnlyList<RoundView> Rounds,
    int? AwaitingVerdict, int RoundsLeft, string? Fault);

/// <summary>
/// Two lights in one round. MatchedBefore counts the lights that already showed their own remembered target before the
/// round, read from the machine's boundary snapshot (motor RAM[0] against controller RAM[0]), out of Pixels.
/// </summary>
public sealed record FollowView(string Run, int Round, LightStory A, LightStory B, int SharedVerdict, int VerdictRecipients,
    int MatchedBefore, int Pixels);

public sealed record WireView(int From, int To, string Kind);

public sealed record InspectView(string Run, int Round, string Kind, string Cell, int Index, int Relay, int Eye, int Controller, int Motor,
    IReadOnlyList<WireView> Wires, IReadOnlyList<ActivationView> Events, string RamBefore, string RamAfter, int LightBefore, int LightAfter,
    bool ProgramsUnchanged, IReadOnlyList<DrawingProgram.Line> ControllerListing, IReadOnlyList<DrawingProgram.Line> MotorListing,
    LightStory Story, bool Verified, string? Gap, string Label);

public sealed record CompareAttempt(int N, string Verdict, string SightedBoard, int SightedMatches, string BlindBoard, int BlindMatches);

public sealed record CompareCheck(string Label, bool Passed);

public sealed record ComparisonView(string Mode, string Label, string Reference, int Side, uint Seed, IReadOnlyList<string> Verdicts,
    IReadOnlyList<CompareAttempt> Attempts, IReadOnlyList<CompareCheck> Checks, bool Verified, int SightedWires, int BlindWires,
    long BlindReturnEvents, long SightedReturnEvents);

/// <summary>
/// A visitor's drawing lesson. The visitor shows a picture once, then judges each whole attempt with one verdict.
/// Everything the network does runs in its neurons; this class only injects the picture or the verdict through the
/// environment port, drains the queue and reads back what the machine reports.
/// </summary>
public sealed class DrawingSession
{
    private sealed class Lesson
    {
        public required int Number { get; init; }
        public required string Name { get; init; }
        public required string Reference { get; init; }
        public List<(int Round, string Board, int Matches, string? Verdict)> Attempts { get; } = [];
        public bool Approved { get; set; }
        /// <summary>Cells whose light met this same target color in an earlier lesson on this machine.</summary>
        public required bool[] Known { get; init; }
    }

    private sealed class RunRecord(DrawingNetwork net)
    {
        public DrawingNetwork Net { get; } = net;
        public List<Round> Rounds { get; } = [];
    }

    private static int generations;
    private readonly int generation = ++generations;
    private readonly RunRecord live;
    private readonly List<Lesson> lessons = [];
    private RunRecord? sighted, blind;
    private ComparisonView? comparison;

    public DrawingSession(int side = 8, bool sight = true, uint seed = 173)
    {
        live = new RunRecord(new DrawingNetwork(side, sight, seed, audited: true));
    }

    private DrawingNetwork Net => live.Net;
    private Lesson? Current => lessons.Count == 0 ? null : lessons[^1];

    /// <summary>Shows a picture once. It starts a new lesson on the same machine, so learned buttons carry over.</summary>
    public DrawingView Show(string picture, string? name = null)
    {
        Guard();
        var round = Net.Show(picture, live.Rounds.Count + 1);
        live.Rounds.Add(round);
        var known = Enumerable.Range(0, Net.Pixels).Select(i => lessons.Any(l => l.Reference[i] == picture[i])).ToArray();
        var lesson = new Lesson { Number = lessons.Count + 1, Name = Clean(name), Reference = picture, Known = known };
        lesson.Attempts.Add((round.Number, DrawingNetwork.BoardText(round.BoardAfter), DrawingNetwork.Matches(round.BoardAfter, picture), null));
        lessons.Add(lesson);
        return View();
    }

    /// <summary>One verdict for the whole attempt. Wrong makes the network try again; Right ends the lesson.</summary>
    public DrawingView Verdict(int attempt, bool right)
    {
        Guard();
        var lesson = Current ?? throw new PlaygroundRuleException("no-lesson", "Show a picture first.");
        if (lesson.Approved) throw new PlaygroundRuleException("decided", "This lesson is over. Show a picture to start another.");
        if (attempt != lesson.Attempts.Count)
            throw new PlaygroundRuleException("stale-attempt", $"That verdict was for attempt {attempt}; the network is on attempt {lesson.Attempts.Count}.");
        var last = lesson.Attempts[^1];
        if (last.Verdict != null) throw new PlaygroundRuleException("decided", "This attempt already has a verdict.");
        var round = Net.Verdict(right, live.Rounds.Count + 1);
        live.Rounds.Add(round);
        lesson.Attempts[^1] = last with { Verdict = right ? "right" : "wrong" };
        if (right) lesson.Approved = true;
        else lesson.Attempts.Add((round.Number, DrawingNetwork.BoardText(round.BoardAfter), DrawingNetwork.Matches(round.BoardAfter, lesson.Reference), null));
        return View();
    }

    private void Guard()
    {
        if (Net.Faulted) throw new DrawingFaultException(Net.FaultMessage ?? "The machine stopped.");
    }

    private static string Clean(string? name)
    {
        var s = new string((name ?? "").Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '\'').Take(24).ToArray()).Trim();
        return s.Length == 0 ? "Your picture" : s;
    }

    public DrawingView View()
    {
        var lesson = Current;
        int? awaiting = lesson is { Approved: false } && lesson.Attempts[^1].Verdict == null ? lesson.Attempts.Count : null;
        var board = Net.ReadBoard();
        int perRound = Net.MaximumEvents("show") + Net.Machine.Options.InstructionBudget + 2 + Net.Pixels + 8;
        int used = Net.Machine.Options.AuditEnabled ? Net.Machine.ReadAudit().Count : 0;
        int left = Math.Max(0, (Net.Machine.Options.MaximumAuditRecords - used) / perRound);
        return new DrawingView(generation, Net.Side, Net.Pixels, Net.Sight, Net.Seed, Net.Machine.Options.NeuronCount, Net.Wires,
            DrawingNetwork.BoardText(board), live.Rounds.Count == 0, lesson is null ? null : LessonOf(lesson), lessons.Select(LessonOf).ToArray(),
            live.Rounds.TakeLast(12).Select(RoundOf).ToArray(), awaiting, left, Net.Faulted ? Net.FaultMessage : null);
    }

    private static LessonView LessonOf(Lesson l)
    {
        var first = l.Attempts[0].Board;
        int knownMatched = Enumerable.Range(0, first.Length).Count(i => l.Known[i] && first[i] == l.Reference[i]);
        return new LessonView(l.Number, l.Name, l.Reference,
            l.Attempts.Select((a, i) => new AttemptView(i + 1, a.Round, a.Board, a.Matches, a.Verdict)).ToArray(), l.Approved,
            l.Known.Count(k => k), knownMatched);
    }

    private static RoundView RoundOf(Round r) => new(r.Number, r.Kind, r.StartTick, r.EndTick, r.Ticks,
        r.After.DeliveredSpikes - r.Before.DeliveredSpikes, r.After.TransmittedSpikes - r.Before.TransmittedSpikes,
        r.After.ExecutedInstructions - r.Before.ExecutedInstructions, r.After.Faults - r.Before.Faults, r.After.PendingSpikes,
        r.QueueAfterTick, Math.Round(r.ComputeMs, 3), Math.Round(r.CaptureMs, 3));

    // ── Evidence ─────────────────────────────────────────────────────────────────────────────────────────────

    private RunRecord RunOf(string run) => run switch
    {
        "live" => live,
        "sighted" => sighted ?? throw new PlaygroundRuleException("no-comparison", "Run the comparison first."),
        "blind" => blind ?? throw new PlaygroundRuleException("no-comparison", "Run the comparison first."),
        _ => throw new PlaygroundRuleException("bad-run", "Unknown recording."),
    };

    private static int RoundIndex(RunRecord run, int round)
    {
        if (run.Rounds.Count == 0) throw new PlaygroundRuleException("no-round", "Nothing has run yet.");
        int index = round <= 0 ? run.Rounds.Count - 1 : round - 1;
        if (index < 0 || index >= run.Rounds.Count) throw new PlaygroundRuleException("no-round", "That round is not in the recording.");
        return index;
    }

    private static int CellIndex(RunRecord run, int cell)
    {
        if (cell < 0 || cell >= run.Net.Pixels) throw new PlaygroundRuleException("bad-cell", "That light is not on this board.");
        return cell;
    }

    /// <summary>What two selected lights did in one round, and the one verdict they shared.</summary>
    public FollowView Follow(string run, int round, int a, int b)
    {
        var r = RunOf(run);
        int index = RoundIndex(r, round);
        var sa = DrawingEvidence.Build(r.Net, r.Rounds, index, CellIndex(r, a)).Story;
        var sb = DrawingEvidence.Build(r.Net, r.Rounds, index, CellIndex(r, b)).Story;
        var rec = r.Rounds[index];
        var relay = rec.Deliveries?.FirstOrDefault(d => d.Neuron == 0);
        int shared = relay is { Neuron: 0 } d0 && rec.Kind != "show" ? d0.Input : 0;
        int recipients = shared == 0 ? 0 : rec.Deliveries!.Count(d => d.Input == shared && r.Net.RoleOf(d.Neuron).Role == "controller");
        int matchedBefore = Enumerable.Range(0, r.Net.Pixels).Count(i =>
            rec.BoardBefore[i] != 0 && rec.BoardBefore[i] - DrawingProgram.MotorBase + 1 == rec.ControllersBefore[i * DrawingNetwork.ControllerRam + DrawingProgram.TargetCell]);
        return new FollowView(run, rec.Number, sa, sb, shared, recipients, matchedBefore, r.Net.Pixels);
    }

    /// <summary>Inside one light: its neurons, wires, recorded events, memory, programs and reconstructed path.</summary>
    public InspectView Inspect(string run, int round, int cell)
    {
        var r = RunOf(run);
        int index = RoundIndex(r, round);
        cell = CellIndex(r, cell);
        var net = r.Net;
        var result = DrawingEvidence.Build(net, r.Rounds, index, cell);
        var rec = r.Rounds[index];
        var wires = new List<WireView> { new(net.Eye(cell), net.Controller(cell), "eye → controller"), new(net.Controller(cell), net.Motor(cell), "controller → motor") };
        if (net.Sight) wires.Add(new(net.Motor(cell), net.Controller(cell), "motor → controller (sight)"));
        wires.Add(new(net.Relay, net.Controller(cell), "verdict relay → controller"));
        bool unchanged = net.Machine.ReadProgram(net.Controller(cell)).AsSpan().SequenceEqual(DrawingProgram.Controller)
            && net.Machine.ReadProgram(net.Motor(cell)).AsSpan().SequenceEqual(DrawingProgram.Motor(net.Tables[cell]))
            && net.Machine.ReadProgram(net.Eye(cell)).AsSpan().SequenceEqual(DrawingProgram.Relay);
        int o = cell * DrawingNetwork.ControllerRam;
        return new InspectView(run, rec.Number, rec.Kind, DrawingProgram.CellName(cell, net.Side), cell, net.Relay, net.Eye(cell), net.Controller(cell), net.Motor(cell),
            wires, result.Activations,
            Convert.ToHexString(rec.ControllersBefore, o, DrawingNetwork.ControllerRam), Convert.ToHexString(rec.ControllersAfter, o, DrawingNetwork.ControllerRam),
            rec.BoardBefore[cell], rec.BoardAfter[cell], unchanged, DrawingProgram.ControllerListing(), DrawingProgram.MotorListing(net.Tables[cell]),
            result.Story, result.Verified, result.Gap, "Reconstructed from the recording");
    }

    internal bool VerifiedWithTamper(int round, int cell, Func<Delivery[], Delivery[]> tamper)
    {
        int index = RoundIndex(live, round);
        return DrawingEvidence.Build(live.Net, live.Rounds, index, cell, tamper(live.Rounds[index].Deliveries!.ToArray())).Verified;
    }

    // ── The fair comparison ──────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Two clean machines with the same seed, picture and button wiring; one has no motor → controller wires. The same
    /// verdicts go to both: the visitor's recorded verdicts for this lesson, or a labeled preset of three rejections.
    /// The visitor's own machine is not touched.
    /// </summary>
    public ComparisonView Compare(string mode)
    {
        string reference; List<bool> verdicts; string label;
        if (mode == "yours")
        {
            // The latest lesson that has verdicts: a lesson just started has none to replay yet.
            var lesson = lessons.LastOrDefault(l => l.Attempts.Any(a => a.Verdict != null))
                ?? throw new PlaygroundRuleException("no-verdicts", "Give at least one verdict first; the comparison replays yours.");
            verdicts = lesson.Attempts.Where(a => a.Verdict != null).Select(a => a.Verdict == "right").ToList();
            reference = lesson.Reference;
            label = $"A replay of your recorded verdicts from lesson {lesson.Number}";
        }
        else if (mode == "three-wrong")
        {
            reference = Current?.Reference ?? DrawingProgram.Scale(DrawingProgram.Heart, Net.Side);
            verdicts = [false, false, false];
            label = "A preset replay: three rejections";
        }
        else throw new PlaygroundRuleException("bad-mode", "Unknown comparison.");

        var s = new RunRecord(new DrawingNetwork(Net.Side, true, Net.Seed, audited: true));
        var b = new RunRecord(new DrawingNetwork(Net.Side, false, Net.Seed, audited: true));
        foreach (var rr in new[] { s, b }) rr.Rounds.Add(rr.Net.Show(reference, 1));
        var attempts = new List<CompareAttempt>();
        void Add(int n, string verdict) => attempts.Add(new CompareAttempt(n, verdict,
            DrawingNetwork.BoardText(s.Rounds[^1].BoardAfter), DrawingNetwork.Matches(s.Rounds[^1].BoardAfter, reference),
            DrawingNetwork.BoardText(b.Rounds[^1].BoardAfter), DrawingNetwork.Matches(b.Rounds[^1].BoardAfter, reference)));
        Add(1, "shown once");
        int k = 1;
        foreach (var right in verdicts)
        {
            foreach (var rr in new[] { s, b }) rr.Rounds.Add(rr.Net.Verdict(right, rr.Rounds.Count + 1));
            if (right) break;
            Add(++k, "after Wrong");
        }

        long Returns(RunRecord rr) => rr.Rounds.Sum(x => x.Deliveries!.LongCount(d => rr.Net.RoleOf(d.Neuron).Role == "controller" && d.Input is >= 5 and <= 8));
        long blindReturns = Returns(b), sightedReturns = Returns(s);
        var checks = new List<CompareCheck>
        {
            new("Both machines start clean, with the same seed and the same picture", s.Net.Seed == b.Net.Seed),
            new("Every motor's button wiring is identical", s.Net.Tables.Zip(b.Net.Tables).All(t => t.First.SequenceEqual(t.Second))),
            new("The only difference is the motor → controller wires", s.Net.Wires - b.Net.Wires == s.Net.Pixels),
            new("The first drawing is identical", s.Rounds[0].BoardAfter.SequenceEqual(b.Rounds[0].BoardAfter)),
            new("Every controller without sight still received the picture", b.Rounds[0].Deliveries!.Count(d => b.Net.RoleOf(d.Neuron).Role == "controller" && d.Input is >= 1 and <= 4) == b.Net.Pixels),
            new("No return signal ever reached a controller without sight", blindReturns == 0),
            new("Both received the same verdicts, once each", s.Rounds.Skip(1).Select(x => x.Kind).SequenceEqual(b.Rounds.Skip(1).Select(x => x.Kind))),
            new("No program changed and no neuron faulted", new[] { s, b }.All(rr => rr.Rounds[^1].After.ProgramWrites == 0 && rr.Rounds[^1].After.Faults == 0)),
        };
        sighted = s; blind = b;
        comparison = new ComparisonView(mode, label, reference, Net.Side, Net.Seed, verdicts.Select(v => v ? "right" : "wrong").ToArray(),
            attempts, checks, checks.All(c => c.Passed), s.Net.Wires, b.Net.Wires, blindReturns, sightedReturns);
        return comparison;
    }

    public ComparisonView? LastComparison => comparison;
}
