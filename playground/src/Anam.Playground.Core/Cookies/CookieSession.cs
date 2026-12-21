using System.Text.Json;

namespace Anam.Playground.Cookies;

/// <summary>The two orders. The words are presentation; Pip only ever receives the badge's token.</summary>
public enum Verb { Add, Take }

/// <summary>A badge, its command token for this lesson, and the order it stands for.</summary>
public sealed record BadgeView(string Verb, string Badge, int Token, string Name);

/// <summary>One try at an order. <see cref="Correct"/> is the customer's judgment; Pip never receives it.</summary>
public sealed record AttemptView(int N, bool Retry, int Output, int Revision, int ActivationId, string? Verdict, int? EditId, bool Correct);

public sealed record OrderView(int Id, string Verb, string Badge, int Token, int Quantity, int Tray, int Expected,
    string Status, bool Pending, IReadOnlyList<AttemptView> Attempts);

/// <summary>A line Pip once had on a page, struck through when a later commit replaced it.</summary>
public sealed record PageHistory(string Op, string Line, int Revision, int EditId);

/// <summary>A candidate that stays in the margin: one the machine declined, or the end of the search.</summary>
public sealed record PageMargin(string Op, string Line, string Note, int EditId);

/// <summary>The last tray served from a page, with the activation that packed it.</summary>
public sealed record PageRun(int OrderId, int Quantity, int Tray, int Output, string Example, int ActivationId);

public sealed record PageView(string Verb, string Badge, int Token, int Slot, string Bytes, string Op, string Line,
    bool Confirmed, bool Opened, IReadOnlyList<PageHistory> History, PageMargin? Margin, PageRun? LastRun);

public sealed record CustomerView(int N, string Verb, string Badge, int Token, int Quantity, int Tray, int Expected, int? Output, bool? Correct, int? ActivationId);

public sealed record ServiceView(IReadOnlyList<CustomerView> Queue, int Next, int FirstTry, int Corrections, int Edits, bool Done, bool ProgramUnchanged);

/// <summary>An owner action outside the learning episode: installing, restoring or giving away a program.</summary>
public sealed record InstallView(int Id, string What, int Revision, string Program);

public sealed record CountersView(int Orders, int Verdicts, int Commits, long ProgramWrites, int AuditRows, int AuditLimit);

public sealed record CookieView(
    string Mode, string Guide, int AddToken, IReadOnlyList<BadgeView> Badges, int Revision,
    string Program, int[] ChangedFromFactory, int[] Ram, IReadOnlyList<PageView> Pages, OrderView? Order,
    ServiceView? Service, bool HasCheckpoint, IReadOnlyList<EditRecord> Edits, IReadOnlyList<InstallView> Installs,
    CountersView Counters, string? Fault);

/// <summary>
/// Pip's bakery: one continuing robot that learns which operation belongs to each badge, then serves customers
/// without feedback. All arithmetic and every edit run in the VM; this class sends inputs, keeps the lesson's
/// bookkeeping and refuses anything the protocol does not allow.
/// </summary>
public sealed class CookieSession
{
    public const int MinQuantity = 1, MaxQuantity = 5, MinTray = 5, MaxTray = 11;
    public const string Moon = "moon", Leaf = "leaf";

    /// <summary>Run the counter: the customers of a shift, from the lesson's brief.</summary>
    public static readonly IReadOnlyList<(Verb Verb, int Quantity, int Tray)> Shift =
    [
        (Verb.Add, 3, 11), (Verb.Take, 3, 11), (Verb.Add, 2, 9), (Verb.Take, 2, 9), (Verb.Take, 5, 10), (Verb.Add, 4, 6),
    ];

    private sealed class Order
    {
        public required int Id;
        public required Verb Verb;
        public required int Quantity, Tray;
        public string Status = "waiting";
        public readonly List<AttemptView> Attempts = [];
    }

    private sealed class Page
    {
        public bool Confirmed;
        public readonly List<PageHistory> History = [];
        public PageMargin? Margin;
        public PageRun? LastRun;
    }

    private readonly List<Activation> log = [];
    private readonly List<EditRecord> edits = [];
    private readonly List<InstallView> installs = [];
    private readonly Dictionary<Verb, Page> pages = new() { [Verb.Add] = new(), [Verb.Take] = new() };
    private readonly List<Order> orders = [];
    private CookieRobot robot;
    private Order? current;
    private int revision;
    private int verdicts;
    private int commits;
    private string? fault;
    private (List<CustomerView> Queue, byte[] Program, long Writes, int Verdicts)? service;

    /// <summary>The checkpoint the lab starts from: the program and RAM once both orders were learned.</summary>
    internal (byte[] Program, byte[] Ram, int AddToken)? Checkpoint { get; private set; }

    public int AddToken { get; }

    /// <summary>A new lesson with blank slots. <paramref name="addToken"/> is the token the Add badge sends (1 or 2).</summary>
    public CookieSession(int addToken = 1)
    {
        if (addToken is not (1 or 2)) throw new PlaygroundRuleException("bad-mapping", "The Add badge must send token 1 or token 2.");
        AddToken = addToken;
        robot = Install(CookieProgram.Factory, "Factory program installed: both pages blank");
    }

    public int TokenOf(Verb verb) => verb == Verb.Add ? AddToken : 3 - AddToken;
    private Verb VerbOf(int token) => token == AddToken ? Verb.Add : Verb.Take;
    private static string BadgeOf(Verb verb) => verb == Verb.Add ? Moon : Leaf;
    private static string Name(Verb verb) => verb == Verb.Add ? "Add" : "Take away";
    private static int Expected(Verb verb, int quantity, int tray) => verb == Verb.Add ? tray + quantity : tray - quantity;

    public static Verb ParseVerb(string verb) => verb switch
    {
        "add" => Verb.Add,
        "take" => Verb.Take,
        _ => throw new PlaygroundRuleException("bad-order", "An order is either Add or Take away."),
    };

    private CookieRobot Install(byte[] program, string what)
    {
        var fresh = CookieRobot.Create(program, editable: true, what, log: log);
        revision++;
        installs.Add(new InstallView(installs.Count + 1, what, revision, CookieProgram.Hex(program)));
        return fresh;
    }

    internal CookieRobot Robot => robot;

    // ---- Teaching -------------------------------------------------------------------------------------------

    /// <summary>A customer hands Pip an order: the badge's token, the number on the card, then the tray.</summary>
    public CookieView Give(string verb, int quantity, int tray)
    {
        var v = ParseVerb(verb);
        Guard(teaching: true);
        if (current is { Status: "waiting" })
            throw new PlaygroundRuleException("verdict-pending", "Tell Pip whether his last box was right, or set that order aside, before the next customer.");
        if (quantity is < MinQuantity or > MaxQuantity) throw new PlaygroundRuleException("bad-quantity", $"An order asks for {MinQuantity} to {MaxQuantity} cookies.");
        if (tray is < MinTray or > MaxTray) throw new PlaygroundRuleException("bad-tray", $"A tray holds {MinTray} to {MaxTray} cookies.");
        current = new Order { Id = orders.Count + 1, Verb = v, Quantity = quantity, Tray = tray };
        orders.Add(current);
        Attempt(current, retry: false);
        return View();
    }

    /// <summary>The customer's one bit about the box Pip just packed. Only for the attempt that is waiting.</summary>
    public CookieView Verdict(int orderId, int attempt, bool right)
    {
        Guard(teaching: true);
        if (current is null || current.Status != "waiting")
            throw new PlaygroundRuleException("no-order", "There is no packed box waiting for a verdict.");
        if (current.Id != orderId || current.Attempts.Count != attempt)
            throw new PlaygroundRuleException("crossed", "That verdict is for a box that is no longer on the counter.");
        var last = current.Attempts[^1];
        if (last.Verdict is not null) throw new PlaygroundRuleException("decided", "This box already has a verdict.");

        int token = TokenOf(current.Verb);
        var activation = Run("verdict", right ? 1 : 0);
        verdicts++;
        var edit = CookieRobot.Classify(edits.Count + 1, activation, token);
        edits.Add(edit);
        current.Attempts[^1] = last with { Verdict = right ? "right" : "wrong", EditId = edit.Id };
        var page = pages[current.Verb];

        switch (edit.Outcome)
        {
            case "approved":
                page.Confirmed = true;
                page.Margin = null;
                current.Status = "approved";
                TakeCheckpoint();
                break;
            case "replaced":
                commits++;
                revision++;
                page.Confirmed = false;
                page.Margin = null;
                if (edit.OldOp != SlotOp.Blank) page.History.Add(new PageHistory(Op(edit.OldOp), Line(edit.OldOp), revision - 1, edit.Id));
                Attempt(current, retry: true);          // the one visible retry of the same order
                break;
            case "identical":
                commits++;
                page.Confirmed = false;
                Attempt(current, retry: true);
                break;
            case "declined":
                page.Margin = new PageMargin(Op(edit.ProposedOp ?? SlotOp.Blank), Line(edit.ProposedOp ?? SlotOp.Blank), "Couldn't save", edit.Id);
                current.Status = "declined";
                break;
            case "exhausted":
                page.Confirmed = false;
                page.Margin = new PageMargin(Op(SlotOp.Subtract), Line(SlotOp.Subtract), "Nothing left to try", edit.Id);
                current.Status = "exhausted";
                break;
        }
        return View();
    }

    /// <summary>Sets the waiting order aside without a verdict. Nothing reaches the machine.</summary>
    public CookieView SetAside()
    {
        Guard(teaching: true);
        if (current is not { Status: "waiting" }) throw new PlaygroundRuleException("no-order", "There is no order waiting.");
        current.Status = "set-aside";
        return View();
    }

    private void Attempt(Order order, bool retry)
    {
        if (!robot.HasHeadroom)
            throw new PlaygroundRuleException("audit-full", "Pip's evidence log is full. Start a new day to keep going; his book comes along.");
        int token = TokenOf(order.Verb);
        int output;
        Activation tray;
        try { (output, tray) = Serve(robot, token, order.Quantity, order.Tray); }
        catch (CookieFaultException e) { fault = e.Message; throw; }
        order.Attempts.Add(new AttemptView(order.Attempts.Count + 1, retry, output, revision, tray.Id, null, null,
            output == Expected(order.Verb, order.Quantity, order.Tray)));
        order.Status = "waiting";
        var op = CookieProgram.Read(tray.ProgramBefore, CookieProgram.SlotOf(token)) ?? SlotOp.Blank;
        pages[order.Verb].LastRun = new PageRun(order.Id, order.Quantity, order.Tray, output, Example(op, order.Quantity), tray.Id);
    }

    /// <summary>
    /// Delivers one order as three data events, each drained before the next, and reads the box from RAM[0].
    /// The input phase must be 0 before and after: no order is ever left half delivered.
    /// </summary>
    internal static (int Output, Activation Tray) Serve(CookieRobot robot, int token, int quantity, int tray)
    {
        if (robot.Ram[CookieProgram.Phase] != 0) throw new InvalidOperationException("Pip is in the middle of another order.");
        foreach (var (kind, value) in new[] { ("token", token), ("quantity", quantity) })
        {
            var a = robot.Deliver(kind, value);
            if (a.Faulted) throw new CookieFaultException(a.Fault ?? "The VM reported a fault.");
        }
        var last = robot.Deliver("tray", tray);
        if (last.Faulted) throw new CookieFaultException(last.Fault ?? "The VM reported a fault.");
        if (last.RamAfter[CookieProgram.Phase] != 0) throw new InvalidOperationException("The order did not complete.");
        return (last.RamAfter[CookieProgram.Box], last);
    }

    private Activation Run(string kind, int value)
    {
        var a = robot.Deliver(kind, value);
        if (a.Faulted)
        {
            fault = a.Fault ?? "The VM reported a fault.";
            throw new CookieFaultException(fault);
        }
        return a;
    }

    private void TakeCheckpoint()
    {
        var (t1, t2) = CookieProgram.Slots(robot.Program);
        if (pages.Values.All(p => p.Confirmed) && t1 != SlotOp.Blank && t2 != SlotOp.Blank)
            Checkpoint = (robot.Program, robot.Ram, AddToken);
    }

    private void Guard(bool teaching)
    {
        if (fault is not null) throw new PlaygroundRuleException("fault", "Pip's machine stopped with a fault. Start a new day or a new lesson.");
        if (teaching && service is not null) throw new PlaygroundRuleException("service", "Pip is running the counter. Teaching and verdicts wait until the shift ends.");
    }

    // ---- Run the counter ------------------------------------------------------------------------------------

    /// <summary>Closes teaching. From here on Pip receives only fresh orders: no verdicts, no corrections, no retries.</summary>
    public CookieView StartService()
    {
        Guard(teaching: true);
        if (current is { Status: "waiting" })
            throw new PlaygroundRuleException("verdict-pending", "Give the waiting box a verdict, or set it aside, before opening the counter.");
        var queue = Shift.Select((c, i) => new CustomerView(i + 1, c.Verb == Verb.Add ? "add" : "take", BadgeOf(c.Verb), TokenOf(c.Verb),
            c.Quantity, c.Tray, Expected(c.Verb, c.Quantity, c.Tray), null, null, null)).ToList();
        service = (queue, robot.Program, robot.Machine.GetStatistics().ProgramWrites, verdicts);
        return View();
    }

    /// <summary>The next customer is served once. A miss stays a miss.</summary>
    public CookieView ServeNext()
    {
        if (fault is not null) Guard(teaching: false);
        if (service is not { } s) throw new PlaygroundRuleException("no-service", "The counter is not open.");
        int n = s.Queue.FindIndex(c => c.Output is null);
        if (n < 0) throw new PlaygroundRuleException("service-done", "Every customer of this shift has been served.");
        if (!robot.HasHeadroom) throw new PlaygroundRuleException("audit-full", "Pip's evidence log is full. Start a new day to keep going; his book comes along.");
        var c = s.Queue[n];
        int output;
        Activation tray;
        try { (output, tray) = Serve(robot, c.Token, c.Quantity, c.Tray); }
        catch (CookieFaultException e) { fault = e.Message; throw; }
        s.Queue[n] = c with { Output = output, Correct = output == c.Expected, ActivationId = tray.Id };
        var verb = VerbOf(c.Token);
        var op = CookieProgram.Read(tray.ProgramBefore, CookieProgram.SlotOf(c.Token)) ?? SlotOp.Blank;
        pages[verb].LastRun = new PageRun(0, c.Quantity, c.Tray, output, Example(op, c.Quantity), tray.Id);
        return View();
    }

    /// <summary>A deliberate return to teaching. The program and the shift's results stay as they are.</summary>
    public CookieView EndService()
    {
        if (service is null) throw new PlaygroundRuleException("no-service", "The counter is not open.");
        service = null;
        return View();
    }

    // ---- Owner controls -------------------------------------------------------------------------------------

    /// <summary>A new working day: the same learned program on a fresh machine with empty RAM.</summary>
    public CookieView NewDay()
    {
        RefuseMidOrder();
        robot = Install(robot.Program, "New day: Pip's current program on a fresh machine with empty memory");
        fault = null;
        current = null;
        return View();
    }

    private void RefuseMidOrder()
    {
        if (current is { Status: "waiting" })
            throw new PlaygroundRuleException("verdict-pending", "Give the waiting box a verdict, or set it aside, first.");
        if (service is not null) throw new PlaygroundRuleException("service", "End the shift first.");
    }

    /// <summary>Saves the lesson as a book: badge assignment and the two slots, never bytes or results.</summary>
    public string SaveBook()
    {
        RefuseMidOrder();
        var (t1, t2) = CookieProgram.Slots(robot.Program);
        return JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["version"] = 1,
            ["fixture"] = CookieProgram.FixtureId,
            ["addToken"] = AddToken,
            ["token1"] = Op(t1),
            ["token2"] = Op(t2),
            ["addConfirmed"] = pages[Verb.Add].Confirmed,
            ["takeConfirmed"] = pages[Verb.Take].Confirmed,
        });
    }

    /// <summary>
    /// Opens a saved book for the next shift: a fresh machine whose program is rebuilt from the factory program and
    /// the two saved slot states. Uploaded or stored bytes are never executed.
    /// </summary>
    public static CookieSession OpenBook(string json)
    {
        int version, addToken;
        string fixture, token1, token2;
        bool addConfirmed, takeConfirmed;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) throw new FormatException();
            var names = root.EnumerateObject().Select(p => p.Name).Order().ToArray();
            if (!names.SequenceEqual(new[] { "addConfirmed", "addToken", "fixture", "takeConfirmed", "token1", "token2", "version" }))
                throw new PlaygroundRuleException("bad-book", "This saved book has fields Pip's bakery does not use.");
            version = root.GetProperty("version").GetInt32();
            if (version != 1) throw new PlaygroundRuleException("bad-book", $"This book was saved by a newer version (version {version}).");
            fixture = root.GetProperty("fixture").GetString()!;
            addToken = root.GetProperty("addToken").GetInt32();
            token1 = root.GetProperty("token1").GetString()!;
            token2 = root.GetProperty("token2").GetString()!;
            addConfirmed = root.GetProperty("addConfirmed").GetBoolean();
            takeConfirmed = root.GetProperty("takeConfirmed").GetBoolean();
        }
        catch (Exception e) when (e is JsonException or FormatException or InvalidOperationException and not PlaygroundRuleException or KeyNotFoundException)
        {
            throw new PlaygroundRuleException("bad-book", "This saved book could not be read.");
        }
        if (fixture != CookieProgram.FixtureId) throw new PlaygroundRuleException("bad-book", "This book belongs to a different version of Pip's program.");
        if (addToken is not (1 or 2)) throw new PlaygroundRuleException("bad-book", "This book's badge assignment is not valid.");
        var s1 = ParseOp(token1);
        var s2 = ParseOp(token2);

        var session = new CookieSession(addToken, CookieProgram.WithSlots(s1, s2), "Saved book installed for the next shift: a fresh machine with empty memory");
        session.pages[Verb.Add].Confirmed = addConfirmed;
        session.pages[Verb.Take].Confirmed = takeConfirmed;
        session.TakeCheckpoint();
        return session;
    }

    private CookieSession(int addToken, byte[] program, string what)
    {
        AddToken = addToken;
        robot = Install(program, what);
    }

    private static SlotOp ParseOp(string op) => op switch
    {
        "blank" => SlotOp.Blank,
        "add" => SlotOp.Add,
        "subtract" => SlotOp.Subtract,
        _ => throw new PlaygroundRuleException("bad-book", "This book has a line Pip cannot read."),
    };

    // ---- Views ----------------------------------------------------------------------------------------------

    internal static string Op(SlotOp op) => op switch { SlotOp.Add => "add", SlotOp.Subtract => "subtract", _ => "blank" };

    internal static string Line(SlotOp op) => op switch
    {
        SlotOp.Add => "Add the number on the card",
        SlotOp.Subtract => "Take away the number on the card",
        _ => "Leave the tray as it is",
    };

    internal static string Example(SlotOp op, int quantity) => op switch
    {
        SlotOp.Add => $"This time, add {quantity}",
        SlotOp.Subtract => $"This time, take away {quantity}",
        _ => "This time, the tray stayed as it was",
    };

    public IReadOnlyList<BadgeView> Badges =>
        [new("add", Moon, TokenOf(Verb.Add), Name(Verb.Add)), new("take", Leaf, TokenOf(Verb.Take), Name(Verb.Take))];

    public CookieView View()
    {
        var program = robot.Program;
        var ram = robot.Ram;
        var factory = CookieProgram.Factory;
        var changed = Enumerable.Range(0, program.Length).Where(i => program[i] != factory[i]).ToArray();
        // The highlighted page is the one that packed the last box: the last served customer during a shift.
        Verb? opened = service is { } sv
            ? (sv.Queue.LastOrDefault(c => c.Output is not null) is { } served ? VerbOf(served.Token) : null)
            : current?.Verb;

        var pageViews = new[] { Verb.Add, Verb.Take }.Select(v =>
        {
            int token = TokenOf(v), slot = CookieProgram.SlotOf(token);
            var op = CookieProgram.Read(program, slot) ?? throw new InvalidOperationException("A page holds an unknown instruction.");
            var p = pages[v];
            return new PageView(v == Verb.Add ? "add" : "take", BadgeOf(v), token, slot, CookieProgram.Hex(program, slot, 3), Op(op), Line(op),
                p.Confirmed, opened == v, p.History.ToArray(), p.Margin, p.LastRun);
        }).ToArray();

        OrderView? order = current is null ? null : new OrderView(current.Id, current.Verb == Verb.Add ? "add" : "take", BadgeOf(current.Verb),
            TokenOf(current.Verb), current.Quantity, current.Tray, Expected(current.Verb, current.Quantity, current.Tray), current.Status,
            current.Status == "waiting", current.Attempts.ToArray());

        ServiceView? serviceView = null;
        if (service is { } s)
        {
            var stats = robot.Machine.GetStatistics();
            bool unchanged = program.SequenceEqual(s.Program);
            serviceView = new ServiceView(s.Queue.ToArray(), s.Queue.FindIndex(c => c.Output is null), s.Queue.Count(c => c.Correct == true),
                verdicts - s.Verdicts, (int)(stats.ProgramWrites - s.Writes), s.Queue.All(c => c.Output is not null), unchanged);
        }

        return new CookieView(Mode(), Guide(pageViews), AddToken, Badges, revision, CookieProgram.Hex(program), changed,
            ram[..4].Select(b => (int)b).ToArray(), pageViews, order, serviceView, Checkpoint is not null, edits.ToArray(), installs.ToArray(),
            new CountersView(orders.Count, verdicts, commits, robot.Machine.GetStatistics().ProgramWrites, robot.AuditRows, CookieRobot.AuditLimit), fault);
    }

    private string Mode() => fault is not null ? "fault" : service is not null ? "service" : "teach";

    private string Guide(PageView[] p)
    {
        if (fault is not null) return "fault";
        if (service is { } s) return s.Queue.All(c => c.Output is not null) ? "service-done" : "service";
        if (current is { Status: "waiting" }) return "verdict";
        if (current is { Status: "exhausted" }) return "exhausted";
        if (current is { Status: "declined" }) return "declined";
        bool addDone = p[0].Confirmed && p[0].Op != "blank", takeDone = p[1].Confirmed && p[1].Op != "blank";
        if (addDone && takeDone) return "ready";
        if (addDone) return "teach-take";
        if (takeDone) return "teach-add";
        return orders.Count == 0 ? "start" : "teach";
    }

    // ---- Inspection -----------------------------------------------------------------------------------------

    /// <summary>One activation with its reconstructed instruction path, shown only when it reproduces the records.</summary>
    public object Inspect(int activationId)
    {
        var a = log.ElementAtOrDefault(activationId - 1) ?? throw new PlaygroundRuleException("no-activation", "There is no such recorded activation.");
        return Describe(a);
    }

    internal static object Describe(Activation a) => new
    {
        a.Id, a.Kind, a.Input, a.Tick, a.Instructions, a.Faulted, a.Fault,
        programBefore = CookieProgram.Hex(a.ProgramBefore),
        programAfter = CookieProgram.Hex(a.ProgramAfter),
        ramBefore = a.RamBefore[..4].Select(b => (int)b).ToArray(),
        ramAfter = a.RamAfter[..4].Select(b => (int)b).ToArray(),
        ramElsewhereZero = a.RamAfter.Skip(4).All(b => b == 0),
        rows = a.Rows.Select(r => new { r.Tick, r.Origin, r.Actor, pc = r.InstructionOffset, r.Operation, r.Success, r.Before, r.After, r.Detail }),
        reconstruction = CookieReplay.Rebuild(a),
    };

    /// <summary>The decoded factory program, for the listing beside the book.</summary>
    public static IReadOnlyList<CookieProgram.Line> Listing(string hex) => CookieProgram.Lines(Convert.FromHexString(hex));
}

/// <summary>The VM stopped with a fault. The session keeps the state inspectable and refuses further orders.</summary>
public sealed class CookieFaultException(string message) : InvalidOperationException(message);
