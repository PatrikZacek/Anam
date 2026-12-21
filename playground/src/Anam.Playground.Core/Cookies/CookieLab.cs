namespace Anam.Playground.Cookies;

/// <summary>One thing a lab robot was given or did. Orders carry the box and the customer's expectation.</summary>
public sealed record LabStep(string Kind, string Label, int? Output, int? Expected, bool? Correct, string? Note);

/// <summary>A precondition or postcondition the lab checked on the machine before showing a comparison.</summary>
public sealed record LabCheck(string Label, bool Passed);

public sealed record LabRobot(string Name, string Detail, string Book, IReadOnlyList<LabStep> Steps, IReadOnlyList<LabCheck> Checks)
{
    public int Orders => Steps.Count(s => s.Kind == "order");
    public int FirstTry => Steps.Count(s => s.Kind == "order" && s.Correct == true);
}

/// <summary>
/// One experiment. <see cref="Verified"/> is false when any check failed; the page then withholds the comparison
/// and shows <see cref="Withheld"/> instead.
/// </summary>
public sealed record LabResult(string Name, bool Verified, string? Withheld, IReadOnlyList<LabRobot> Robots);

/// <summary>
/// Experiments on where Pip's habit lives. Each starts independently from the session's checkpoint on fresh,
/// isolated machines; the visitor's own Pip is never touched. Installing a program here is an owner action outside
/// the learning episode, and each robot says how it was set up.
/// </summary>
public static class CookieLab
{
    public static readonly IReadOnlyList<string> Names = ["erase", "restore", "lock", "mia", "one-page"];

    public static LabResult Run(CookieSession session, string name)
    {
        var cp = session.Checkpoint ?? throw new PlaygroundRuleException("no-checkpoint",
            "Teach Pip both orders first. The experiments start from the moment both pages were learned and approved.");
        var ctx = new Context(cp.Program, cp.Ram, cp.AddToken);
        var result = name switch
        {
            "erase" => Erase(ctx),
            "restore" => Restore(ctx),
            "lock" => Lock(ctx),
            "mia" => Mia(ctx),
            "one-page" => OnePage(ctx),
            _ => throw new PlaygroundRuleException("bad-experiment", "There is no such experiment."),
        };
        bool ok = result.Robots.All(r => r.Checks.All(c => c.Passed));
        return ok ? result : result with
        {
            Verified = false,
            Withheld = "A check on the machine failed, so this comparison is withheld: " +
                string.Join("; ", result.Robots.SelectMany(r => r.Checks).Where(c => !c.Passed).Select(c => c.Label)),
        };
    }

    private sealed record Context(byte[] Program, byte[] Ram, int AddToken)
    {
        public int Token(Verb v) => v == Verb.Add ? AddToken : 3 - AddToken;
    }

    private static string Book(byte[] program, Context c)
    {
        var slots = CookieProgram.Slots(program, IsOneSlot(program) ? CookieProgram.OneSlot : CookieProgram.Factory);
        if (IsOneSlot(program)) return $"One page for both badges: {CookieSession.Line(slots.Token1)}";
        SlotOp Of(Verb v) => c.Token(v) == 1 ? slots.Token1 : slots.Token2;
        return $"Moon page: {CookieSession.Line(Of(Verb.Add))}. Leaf page: {CookieSession.Line(Of(Verb.Take))}.";
    }

    private static bool IsOneSlot(byte[] program) =>
        Enumerable.Range(0, program.Length).All(i => CookieProgram.InSlot(i) || program[i] == CookieProgram.OneSlot[i]);

    private static LabStep Order(CookieRobot robot, Context c, Verb verb, int quantity, int tray)
    {
        var (output, a) = CookieSession.Serve(robot, c.Token(verb), quantity, tray);
        int expected = verb == Verb.Add ? tray + quantity : tray - quantity;
        int slot = IsOneSlot(a.ProgramBefore) ? CookieProgram.SlotToken1 : CookieProgram.SlotOf(c.Token(verb));
        var op = CookieProgram.Read(a.ProgramBefore, slot) ?? SlotOp.Blank;
        return new LabStep("order", $"{(verb == Verb.Add ? "Add" : "Take away")} {quantity} · tray of {tray}", output, expected, output == expected,
            CookieSession.Line(op));
    }

    private static (LabStep Step, EditRecord Edit) Wrong(CookieRobot robot, Context c, Verb verb)
    {
        var a = robot.Deliver("verdict", 0);
        if (a.Faulted) throw new CookieFaultException(a.Fault ?? "The VM reported a fault.");
        int token = IsOneSlot(a.ProgramBefore) ? 1 : c.Token(verb);
        var edit = CookieRobot.Classify(0, a, token);
        string note = edit.Outcome switch
        {
            "replaced" => $"Pip committed a new line: {CookieSession.Line(edit.NewOp)}.",
            "identical" => "Pip committed the same bytes again. Nothing changed.",
            "declined" => $"Pip pencilled \"{CookieSession.Line(edit.ProposedOp ?? SlotOp.Blank)}\" in the margin. The machine declined the commit: couldn't save.",
            "exhausted" => "The page already says Take away. Pip has nothing left to try.",
            _ => "",
        };
        return (new LabStep("verdict", "Wrong", null, null, null, note), edit);
    }

    private static LabStep Right(CookieRobot robot)
    {
        var a = robot.Deliver("verdict", 1);
        if (a.Faulted) throw new CookieFaultException(a.Fault ?? "The VM reported a fault.");
        if (!a.ProgramBefore.SequenceEqual(a.ProgramAfter)) throw new InvalidOperationException("Approval changed the program.");
        return new LabStep("verdict", "Right", null, null, null, "Kept as it is.");
    }

    private static IEnumerable<LabStep> ServeShift(CookieRobot robot, Context c) =>
        CookieSession.Shift.Select(s => Order(robot, c, s.Verb, s.Quantity, s.Tray)).ToArray();

    private static LabCheck Writes(CookieRobot robot, long expected) =>
        new($"The machine counted {expected} program writes", robot.Machine.GetStatistics().ProgramWrites == expected);

    private static LabResult Erase(Context c)
    {
        var robot = CookieRobot.Create(c.Program, editable: true, "Lab: Pip's learned program on a machine with all 256 RAM bytes cleared");
        var checks = new List<LabCheck>
        {
            new("The program is byte for byte the learned one", robot.Program.SequenceEqual(c.Program)),
            new("All 256 RAM bytes are zero before the next tray", robot.Ram.All(b => b == 0)),
            new("Nothing is waiting in the queue", robot.Machine.GetStatistics().PendingSpikes == 0),
        };
        var steps = new List<LabStep>
        {
            new("setup", "Memory erased", null, null, null, $"Pip's last box was {c.Ram[CookieProgram.Box]}. Now RAM[0] reads {robot.Ram[CookieProgram.Box]}."),
            Order(robot, c, Verb.Add, 3, 11),
            Order(robot, c, Verb.Take, 3, 11),
        };
        checks.Add(new("The program did not change while serving", robot.Program.SequenceEqual(c.Program)));
        checks.Add(Writes(robot, 0));
        return new LabResult("erase", true, null, [new LabRobot("Pip, memory erased", "Same learned bytes, empty memory.", Book(robot.Program, c), steps, checks)]);
    }

    private static LabResult Restore(Context c)
    {
        var robot = CookieRobot.Create(CookieProgram.Factory, editable: true, "Lab: factory program; memory carried over by replaying the last order");
        var steps = new List<LabStep>();
        int token = c.Ram[CookieProgram.Token];
        if (token != 0)
        {
            // Reconstructed control: a blank slot passes its tray straight through, so replaying the last token,
            // quantity and the old box as the tray rebuilds RAM exactly. These are setup events, not customers.
            foreach (var (kind, value) in new[] { ("token", token), ("quantity", (int)c.Ram[CookieProgram.Quantity]), ("tray", (int)c.Ram[CookieProgram.Box]) })
            {
                var a = robot.Deliver(kind, value);
                if (a.Faulted) throw new CookieFaultException(a.Fault ?? "The VM reported a fault.");
            }
            steps.Add(new("setup", "Memory carried over", null, null, null,
                $"Setup events (reconstructed control): badge token {token}, number {c.Ram[CookieProgram.Quantity]}, and the old box {c.Ram[CookieProgram.Box]} as the tray."));
        }
        var checks = new List<LabCheck>
        {
            new("The program is the factory program", robot.Program.SequenceEqual(CookieProgram.Factory)),
            new("All 256 RAM bytes equal trained Pip's memory", robot.Ram.SequenceEqual(c.Ram)),
        };
        steps.Add(new("setup", "Last box still remembered", null, null, null, $"RAM[0] still reads {robot.Ram[CookieProgram.Box]}, the last box trained Pip packed."));
        if (checks.All(x => x.Passed))
        {
            steps.Add(Order(robot, c, Verb.Add, 3, 11));
            steps.Add(Order(robot, c, Verb.Take, 3, 11));
        }
        checks.Add(Writes(robot, 0));
        return new LabResult("restore", true, null, [new LabRobot("Pip, original code", "Factory program, memory kept.", Book(robot.Program, c), steps, checks)]);
    }

    private static LabRobot FreshAttempt(Context c, bool editable)
    {
        var robot = CookieRobot.Create(CookieProgram.Factory, editable, editable ? "Lab: fresh factory Pip, edits allowed" : "Lab: fresh factory Pip, edits locked");
        var steps = new List<LabStep> { Order(robot, c, Verb.Add, 3, 8) };
        var (wrong, edit) = Wrong(robot, c, Verb.Add);
        steps.Add(wrong);
        steps.Add(Order(robot, c, Verb.Add, 3, 8));
        var checks = new List<LabCheck>
        {
            new("Pip made a candidate and offered it for commit", edit.BeginPc is not null && edit.CommitPc is not null),
            editable
                ? new("The machine accepted the commit", edit.Outcome == "replaced")
                : new("The machine declined the commit and the program is unchanged", edit.Outcome == "declined" && robot.Program.SequenceEqual(CookieProgram.Factory)),
            Writes(robot, editable ? 1 : 0),
        };
        return new LabRobot(editable ? "Fresh Pip, edits allowed" : "Fresh Pip, edits locked",
            editable ? "Factory program; the machine may commit his edits." : "Factory program; the machine refuses every commit.",
            Book(robot.Program, c), steps, checks);
    }

    private static LabResult Lock(Context c)
    {
        var trained = CookieRobot.Create(c.Program, editable: false, "Lab: Pip's learned program, edits locked");
        var steps = ServeShift(trained, c).ToList();
        var checks = new List<LabCheck>
        {
            new("The learned program is unchanged", trained.Program.SequenceEqual(c.Program)),
            Writes(trained, 0),
        };
        return new LabResult("lock", true, null,
        [
            FreshAttempt(c, editable: true),
            FreshAttempt(c, editable: false),
            new LabRobot("Trained Pip, edits locked", "Learned program; the machine refuses every commit.", Book(trained.Program, c), steps, checks),
        ]);
    }

    private static LabResult Mia(Context c)
    {
        LabRobot Robot(string name, byte[] program, string detail)
        {
            var robot = CookieRobot.Create(program, editable: false, $"Lab: {name}: program installed on a clean robot", writesFrozen: true);
            var checks = new List<LabCheck>
            {
                new("A clean robot: empty memory and no lesson history", robot.Ram.All(b => b == 0) && robot.Activations.Count == 0),
            };
            var steps = ServeShift(robot, c).ToList();
            checks.Add(new("The program never changed", robot.Program.SequenceEqual(program)));
            checks.Add(Writes(robot, 0));
            return new LabRobot(name, detail, Book(robot.Program, c), steps, checks);
        }
        return new LabResult("mia", true, null,
        [
            Robot("Mia with Pip's book", c.Program, "Only Pip's learned program, on a robot that never had a lesson. Writes are frozen."),
            Robot("Mia with a blank book", CookieProgram.Factory, "The original program on the same kind of robot. Writes are frozen."),
        ]);
    }

    private static LabResult OnePage(Context c)
    {
        var robot = CookieRobot.Create(CookieProgram.OneSlot, editable: true, "Lab: a robot with one page for both badges");
        var steps = new List<LabStep>();
        foreach (var verb in new[] { Verb.Add, Verb.Take })
        {
            var order = Order(robot, c, verb, 3, 8);
            steps.Add(order);
            while (order.Correct != true)
            {
                var (wrong, edit) = Wrong(robot, c, verb);
                steps.Add(wrong);
                if (edit.Outcome is not ("replaced" or "identical")) break;
                order = Order(robot, c, verb, 3, 8) with { Kind = "order", Label = $"Retry · {(verb == Verb.Add ? "Add" : "Take away")} 3 · tray of 8" };
                steps.Add(order);
            }
            if (order.Correct == true) steps.Add(Right(robot));
        }
        var lessonSteps = steps.Count;
        steps.Add(new("setup", "Lesson over. Now the counter.", null, null, null, null));
        steps.Add(Order(robot, c, Verb.Add, 3, 11));
        steps.Add(Order(robot, c, Verb.Take, 3, 11));

        var pip = CookieRobot.Create(c.Program, editable: true, "Lab: Pip's learned program on a fresh machine");
        var pipSteps = new List<LabStep> { Order(pip, c, Verb.Add, 3, 11), Order(pip, c, Verb.Take, 3, 11) };
        return new LabResult("one-page", true, null,
        [
            new LabRobot("A robot with one page", "The same lesson, but one page for both badges.", Book(robot.Program, c), steps,
                [new("Only the shared page changed", CookieProgram.Read(robot.Program, CookieProgram.SlotToken2) == SlotOp.Blank), new("The lesson ran", lessonSteps > 2)]),
            new LabRobot("Pip with two pages", "Pip's learned program on a fresh machine.", Book(pip.Program, c), pipSteps,
                [new("The program is the learned one", pip.Program.SequenceEqual(c.Program)), Writes(pip, 0)]),
        ]);
    }
}
