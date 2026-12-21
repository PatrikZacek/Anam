using Anam.Engine;

namespace Anam.Playground.Drawing;

/// <summary>One reconstructed instruction: what it is, what it means, and what it did with the recorded values.</summary>
public sealed record TraceStep(int Pc, string Label, string Text, string Plain, string Did);

/// <summary>One activation of a neuron, as recorded, with its reconstructed path when it could be verified.</summary>
public sealed record ActivationView(long Tick, int Neuron, string Role, int Input, string Meaning, int Instructions, string? Fault,
    IReadOnlyList<TraceStep> Steps, IReadOnlyList<int> Sent);

/// <summary>What one light did in one round, read from the machine and checked against its recording.</summary>
public sealed record LightStory(
    string Cell, int Index, int Eye, int Controller, int Motor, string Round, int RoundNumber,
    string Heard, int? Target, int? SeenBefore, int? EntryBefore, int? EntryAfter, string Decision,
    int? Button, int? LightBefore, int? LightAfter, int? SeenAfter, int SeenStored, bool ReturnWire,
    IReadOnlyList<TriedButton> Tried, bool Verified, string? Gap);

/// <summary>A button this light has pressed for a target, and the color the board showed afterwards.</summary>
public sealed record TriedButton(int Target, int Button, int Color, int Round);

/// <summary>
/// Rebuilds a light's activations from the recording: the inputs the machine accepted, the controller's RAM at the
/// round boundaries and the fixed programs. The path is shown only when it reproduces every recorded instruction count,
/// every delivery between the light's neurons and the RAM the machine reported afterwards. Registers in it are
/// reconstructed, never observed: the machine records no instruction rows on this profile.
/// </summary>
internal static class DrawingEvidence
{
    internal sealed record Result(bool Verified, string? Gap, List<ActivationView> Activations, LightStory Story);

    public static Result Build(DrawingNetwork net, IReadOnlyList<Round> rounds, int roundIndex, int cell, Delivery[]? deliveriesOverride = null)
    {
        var round = rounds[roundIndex];
        int p = net.Pixels, eye = net.Eye(cell), ctl = net.Controller(cell), motor = net.Motor(cell);
        string name = DrawingProgram.CellName(cell, net.Side);
        var all = deliveriesOverride ?? round.Deliveries;
        var activations = new List<ActivationView>();
        string? gap = null;
        void Fail(string why) => gap ??= why;

        var pre = round.ControllersBefore.AsSpan(cell * DrawingNetwork.ControllerRam, DrawingNetwork.ControllerRam).ToArray();
        var post = round.ControllersAfter.AsSpan(cell * DrawingNetwork.ControllerRam, DrawingNetwork.ControllerRam).ToArray();
        int lightBefore = round.BoardBefore[cell], lightAfter = round.BoardAfter[cell];

        if (all is null) Fail("This machine kept no activation records, so there is nothing to check.");
        var mine = (all ?? []).Where(d => d.Neuron == 0 || d.Neuron == eye || d.Neuron == ctl || d.Neuron == motor).ToList();

        // The programs on the machine must be the fixtures.
        if (!net.Machine.ReadProgram(ctl).AsSpan().SequenceEqual(DrawingProgram.Controller)) Fail("The controller's program differs from the fixture.");
        var motorCode = DrawingProgram.Motor(net.Tables[cell]);
        if (!net.Machine.ReadProgram(motor).AsSpan().SequenceEqual(motorCode)) Fail("The motor's program differs from its fixture.");

        var ctlRam = new byte[256]; pre.CopyTo(ctlRam, 0);
        var motorRam = new byte[256]; motorRam[0] = (byte)lightBefore;
        var expected = new List<(long Tick, int Neuron, int Value)>();   // deliveries the recorded sends must produce
        int? heard = null, button = null, seenAfter = null;

        foreach (var d in mine)
        {
            if (d.Faulted) Fail($"Neuron {d.Neuron} faulted at tick {d.Tick}: {d.Fault}");
            string role = d.Neuron == 0 ? "relay" : d.Neuron == eye ? "eye" : d.Neuron == ctl ? "controller" : "motor";
            byte[] program = role is "relay" or "eye" ? DrawingProgram.Relay : role == "controller" ? DrawingProgram.Controller : motorCode;
            var ram = role == "controller" ? ctlRam : role == "motor" ? motorRam : new byte[256];
            var run = Interpret(program, ram, d.Input, role == "controller" ? DrawingProgram.ControllerLabels : null, role == "controller");
            if (run.Instructions != d.Instructions) Fail($"{Role(role)} {d.Neuron} at tick {d.Tick}: the recording says {d.Instructions} instructions, the reconstruction {run.Instructions}.");
            if (run.Fault != null) Fail($"{Role(role)} {d.Neuron} at tick {d.Tick}: {run.Fault}");

            // Arrivals the recording must contain if this neuron's sends were delivered.
            if (role == "relay") { if (d.Input != DrawingProgram.Wrong && d.Input != DrawingProgram.Right) Fail("The verdict relay received an unknown signal."); }
            else
            {
                int to = role == "eye" ? ctl : role == "controller" ? motor : ctl;
                bool wired = role != "motor" || net.Sight;
                foreach (var v in run.Sent) if (wired) expected.Add((d.Tick + 1, to, v));
            }
            if (role == "controller")
            {
                if (d.Input is DrawingProgram.Wrong or DrawingProgram.Right) heard = d.Input;
                if (d.Input is >= DrawingProgram.MotorBase and <= DrawingProgram.MotorBase + 3) seenAfter = d.Input - DrawingProgram.MotorBase;
            }
            if (role == "motor") button = d.Input;
            activations.Add(new ActivationView(d.Tick, d.Neuron, role, d.Input, Meaning(role, d.Input), d.Instructions, d.Fault,
                role == "controller" ? run.Steps : [], run.Sent));
        }

        // The relay's verdict reaches this controller one tick later.
        foreach (var r in mine.Where(d => d.Neuron == 0)) expected.Add((r.Tick + 1, ctl, r.Input));
        // Every controller or motor activation must be one of the expected arrivals, and every arrival must happen.
        var arrivals = mine.Where(d => d.Neuron == ctl || d.Neuron == motor).Select(d => (d.Tick, d.Neuron, (int)d.Input)).ToList();
        foreach (var e in expected)
            if (!arrivals.Remove(e)) Fail($"A signal {e.Value} for neuron {e.Neuron} at tick {e.Tick} was sent but never delivered.");
        foreach (var a in arrivals) Fail($"Neuron {a.Item2} received {a.Item3} at tick {a.Item1} from no recorded sender.");

        if (all != null)
        {
            if (!ctlRam.AsSpan(0, DrawingNetwork.ControllerRam).SequenceEqual(post)) Fail("The reconstructed controller memory differs from what the machine reported.");
            if (motorRam[0] != lightAfter) Fail("The reconstructed light differs from the motor's memory.");
            if (!net.Sight && mine.Any(d => d.Neuron == ctl && d.Input >= DrawingProgram.MotorBase && d.Input <= DrawingProgram.MotorBase + 3))
                Fail("A controller without sight received a return signal.");

            // The event that starts the round must be in the recording: a picture reaches the eye, a verdict reaches the relay.
            // Without it an empty recording would agree with a light that did nothing.
            var eyeRows = mine.Where(d => d.Neuron == eye).ToList();
            var relayRows = mine.Where(d => d.Neuron == 0).ToList();
            if (round.Kind == "show")
            {
                if (eyeRows.Count != 1 || eyeRows[0].Input is < 1 or > 4 || eyeRows[0].Tick != round.StartTick + 1)
                    Fail("The recording does not show the picture reaching this light's eye exactly once.");
                if (relayRows.Count != 0) Fail("A verdict was recorded in a round that only showed the picture.");
            }
            else
            {
                int signal = round.Kind == "right" ? DrawingProgram.Right : DrawingProgram.Wrong;
                if (relayRows.Count != 1 || relayRows[0].Input != signal || relayRows[0].Tick != round.StartTick + 1)
                    Fail($"The recording does not show the verdict {signal} reaching the relay exactly once.");
                else if (!mine.Any(d => d.Neuron == ctl && d.Input == signal && d.Tick == relayRows[0].Tick + 1))
                    Fail("The recording does not show the verdict reaching this light's controller.");
                if (eyeRows.Count != 0) Fail("The picture was recorded again in a verdict round.");
            }
        }

        bool verified = gap == null;
        // Colors in the story are display colors (0 off, 1 red, 2 yellow, 3 green); the controller stores them plus one.
        int? target = post[DrawingProgram.TargetCell] is var t and >= 1 and <= 4 ? t - 1 : null;
        int? preTarget = pre[DrawingProgram.TargetCell] is var u and >= 1 and <= 4 ? u - 1 : null;
        int? decisionTarget = round.Kind == "show" ? target : preTarget;
        int? entryBefore = decisionTarget is int k ? pre[k + 1] : null;
        int? entryAfter = decisionTarget is int k2 ? post[k2 + 1] : null;
        int? seenBefore = pre[DrawingProgram.SeenCell] is var s and >= 1 and <= 4 ? s - 1 : null;
        string decision = round.Kind switch
        {
            "show" => entryBefore is > 0 ? "remembered" : "first",
            "right" => "quiet",
            _ => seenBefore == preTarget && preTarget != null ? "keep" : "try",
        };
        string heardText = round.Kind == "show" ? "picture" : heard == DrawingProgram.Wrong ? "wrong" : heard == DrawingProgram.Right ? "right" : "nothing";

        var story = new LightStory(name, cell, eye, ctl, motor, round.Kind, round.Number, heardText,
            target, seenBefore, entryBefore, entryAfter, decision,
            button, Color(lightBefore), Color(lightAfter), seenAfter, post[DrawingProgram.SeenCell], net.Sight,
            Tried(net, rounds, roundIndex, cell), verified, gap);
        return new Result(verified, gap, verified ? activations : activations.Select(a => a with { Steps = [] }).ToList(), story);
    }

    private static int? Color(int motorRam) => motorRam == 0 ? null : motorRam - DrawingProgram.MotorBase;

    /// <summary>Buttons this light pressed up to this round, each with the color the board then showed.</summary>
    private static List<TriedButton> Tried(DrawingNetwork net, IReadOnlyList<Round> rounds, int upTo, int cell)
    {
        var list = new List<TriedButton>();
        int motor = net.Motor(cell);
        for (int r = 0; r <= upTo; r++)
        {
            var round = rounds[r];
            var press = round.Deliveries?.LastOrDefault(d => d.Neuron == motor);
            if (press is not { } pd || pd.Neuron != motor) continue;
            int target = round.ControllersAfter[cell * DrawingNetwork.ControllerRam + DrawingProgram.TargetCell] - 1;
            var item = new TriedButton(target, pd.Input, round.BoardAfter[cell] - DrawingProgram.MotorBase, round.Number);
            if (!list.Any(x => x.Target == item.Target && x.Button == item.Button)) list.Add(item);
        }
        return list;
    }

    private static string Role(string role) => role switch { "relay" => "The verdict relay", "eye" => "Eye", "controller" => "Controller", _ => "Motor" };

    public static string Meaning(string role, int input) => role switch
    {
        "relay" => input == DrawingProgram.Wrong ? "Wrong, for the whole picture" : input == DrawingProgram.Right ? "Right, for the whole picture" : "unknown",
        "eye" => $"the picture's pixel: {DrawingProgram.ColorName(input - 1)}",
        "motor" => $"press button {input}",
        _ => input switch
        {
            >= 1 and <= 4 => $"target from the eye: {DrawingProgram.ColorName(input - 1)}",
            >= 5 and <= 8 => $"my light shows {DrawingProgram.ColorName(input - 5)}",
            DrawingProgram.Wrong => "the verdict: Wrong",
            DrawingProgram.Right => "the verdict: Right",
            _ => "unknown",
        },
    };

    internal sealed record Run(List<TraceStep> Steps, List<int> Sent, int Instructions, string? Fault);

    /// <summary>
    /// A bounded interpreter for the instructions these fixtures use. It runs on a copy of the recorded RAM and never
    /// touches the machine.
    /// </summary>
    internal static Run Interpret(byte[] program, byte[] ram, int input, IReadOnlyDictionary<int, string>? labels, bool describe)
    {
        var r = new byte[8];
        var steps = new List<TraceStep>();
        var sent = new List<int>();
        int pc = 0, n = 0;
        string Lbl(int at) => labels != null && labels.TryGetValue(at, out var l) ? l : "";
        string ColorOf(int code) => code is >= 1 and <= 4 ? $" ({DrawingProgram.ColorName(code - 1)})" : "";
        var listing = describe ? DrawingProgram.ControllerListing().ToDictionary(l => l.Pc) : null;
        while (n < 128)
        {
            if (pc >= program.Length) return new Run(steps, sent, n, "ran past the end of the program");
            n++;
            int at = pc;
            var op = (OpCode)program[pc];
            int width = BytecodeVerifier.Width(op);
            var a = program.AsSpan(pc + 1, width - 1).ToArray();
            pc += width;
            string did;
            switch (op)
            {
                case OpCode.ReadSpike: r[a[0]] = (byte)input; did = $"R{a[0]} ← {input}"; break;
                case OpCode.LoadImmediate: r[a[0]] = a[1]; did = $"R{a[0]} ← {a[1]}"; break;
                case OpCode.Add: { int x = r[a[0]], y = r[a[1]]; r[a[0]] = unchecked((byte)(x + y)); did = $"R{a[0]} ← {x} + {y} = {r[a[0]]}"; break; }
                case OpCode.Subtract:
                    {
                        int x = r[a[0]], y = r[a[1]]; r[a[0]] = unchecked((byte)(x - y));
                        did = $"R{a[0]} ← {x} − {y} = {r[a[0]]}" + (x < y ? " (wraps around)" : "");
                        break;
                    }
                case OpCode.GreaterThan: { int x = r[a[1]], y = r[a[2]]; r[a[0]] = (byte)(x > y ? 1 : 0); did = $"R{a[0]} ← {x} > {y} = {r[a[0]]}"; break; }
                case OpCode.JumpIfZero:
                    {
                        int target = a[1] | (a[2] << 8);
                        if (r[a[0]] == 0) { pc = target; did = $"R{a[0]} is 0: jump to {Lbl(target)} @{target}".Replace(" to  @", " to @"); }
                        else did = $"R{a[0]} is {r[a[0]]}: continue to @{pc}";
                        break;
                    }
                case OpCode.Jump: { int target = a[0] | (a[1] << 8); pc = target; did = $"jump to {Lbl(target)} @{target}".Replace("to  @", "to @"); break; }
                case OpCode.LoadMemory: r[a[0]] = ram[a[1]]; did = $"R{a[0]} ← RAM[{a[1]}] = {r[a[0]]}{ColorOf(r[a[0]])}"; break;
                case OpCode.StoreMemory: did = $"RAM[{a[0]}] ← {r[a[1]]}{ColorOf(r[a[1]])} (was {ram[a[0]]})"; ram[a[0]] = r[a[1]]; break;
                case OpCode.LoadIndirect: { int addr = r[a[1]]; r[a[0]] = ram[addr]; did = $"R{a[0]} ← RAM[{addr}] = {r[a[0]]}"; break; }
                case OpCode.StoreIndirect: { int addr = r[a[0]]; did = $"RAM[{addr}] ← {r[a[1]]} (was {ram[addr]})"; ram[addr] = r[a[1]]; break; }
                case OpCode.Transmit: sent.Add(r[a[0]]); did = $"send {r[a[0]]}"; break;
                case OpCode.Halt:
                    if (describe) steps.Add(new TraceStep(at, Lbl(at), "HALT", listing![at].Plain, "stop"));
                    return new Run(steps, sent, n, null);
                default: return new Run(steps, sent, n, $"instruction {op} at @{at} is not part of this fixture");
            }
            if (describe) steps.Add(new TraceStep(at, Lbl(at), DrawingProgram.Text(op, a, labels), listing![at].Plain, did));
        }
        return new Run(steps, sent, n, "ran out of its instruction budget");
    }
}
