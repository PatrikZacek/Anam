using System.Diagnostics;
using System.Globalization;
using Anam.Engine;

namespace Anam.Playground.Drawing;

/// <summary>One event the machine accepted and ran, read from its own activation record.</summary>
public readonly record struct Delivery(long Tick, int Neuron, byte Input, int Instructions, bool Faulted, string? Fault);

/// <summary>A machine fault: the network stopped and its evidence is incomplete.</summary>
public sealed class DrawingFaultException(string message) : InvalidOperationException(message);

/// <summary>
/// One round on the network: a Show or one verdict, from injection until the queue drains. Everything in it was read
/// from the machine: counters, activation records and boundary snapshots of every controller and motor.
/// </summary>
internal sealed class Round
{
    public required int Number { get; init; }
    public required string Kind { get; init; }              // show, wrong, right
    public required long StartTick { get; init; }
    public required long EndTick { get; init; }
    public required int Ticks { get; init; }
    public required MachineStatistics Before { get; init; }
    public required MachineStatistics After { get; init; }
    /// <summary>Accepted events in machine order, or null when the machine kept no audit.</summary>
    public required Delivery[]? Deliveries { get; init; }
    /// <summary>RAM[0..5] of every controller, before and after: six bytes per pixel.</summary>
    public required byte[] ControllersBefore { get; init; }
    public required byte[] ControllersAfter { get; init; }
    /// <summary>RAM[0] of every motor: 0 when the motor never ran, otherwise 5..8.</summary>
    public required byte[] BoardBefore { get; init; }
    public required byte[] BoardAfter { get; init; }
    /// <summary>Pending events after each tick of the round.</summary>
    public required int[] QueueAfterTick { get; init; }
    public required double ComputeMs { get; init; }
    public required double CaptureMs { get; init; }
}

/// <summary>
/// The drawing network on its own machine: one verdict relay, P eyes, P controllers and P motors, wired eye →
/// controller → motor → controller, and relay → every controller. Without sight the motor → controller wires are
/// left out and nothing else changes. Core is frozen after installation; nothing in this class touches a neuron's
/// RAM or program afterwards.
/// </summary>
internal sealed class DrawingNetwork
{
    public const int ControllerRam = 6;
    public int Side { get; }
    public int Pixels { get; }
    public bool Sight { get; }
    public uint Seed { get; }
    public bool Audited { get; }
    public NeuralMachine Machine { get; }
    public byte[][] Tables { get; }
    public int Wires { get; }
    public bool Faulted { get; private set; }
    public string? FaultMessage { get; private set; }
    private int auditSeen;

    public int Relay => 0;
    public int Eye(int i) => 1 + i;
    public int Controller(int i) => 1 + Pixels + i;
    public int Motor(int i) => 1 + 2 * Pixels + i;

    /// <summary>The pixel a neuron belongs to and its role.</summary>
    public (string Role, int Pixel) RoleOf(int neuron) =>
        neuron == 0 ? ("relay", -1)
        : neuron <= Pixels ? ("eye", neuron - 1)
        : neuron <= 2 * Pixels ? ("controller", neuron - 1 - Pixels)
        : ("motor", neuron - 1 - 2 * Pixels);

    public static int AuditCapacity(int pixels) => Math.Max(20_000, 24 * (4 * pixels + 2) + 4 * 130);

    public static SimulationOptions OptionsFor(int pixels, bool audited) => new()
    {
        NeuronCount = 3 * pixels + 1,
        MemoryBytes = 256,
        MaximumProgramBytes = 512,
        InstructionBudget = 128,
        DecayPerTick = 0,
        ReinforcementPerSpike = 0,
        StructuralPlasticityEnabled = false,
        SelfModificationEnabled = false,
        GeneralizedEditingEnabled = false,
        FrozenProgramsAndSynapses = true,
        SpikeProtocolV2 = false,
        LocalPlasticityV1 = false,
        MaximumSynapses = 4 * pixels + 8,
        MaximumPendingEvents = 2 * pixels + 8,
        MaximumEventsPerRun = 2 * pixels + 8,
        AuditEnabled = audited,
        MaximumAuditRecords = AuditCapacity(pixels),
    };

    public DrawingNetwork(int side, bool sight, uint seed, bool audited)
    {
        if (side is not (8 or 16 or 32)) throw new PlaygroundRuleException("bad-size", "The board is 8, 16 or 32 pixels on a side.");
        Side = side; Pixels = side * side; Sight = sight; Seed = seed; Audited = audited;
        Tables = DrawingProgram.MotorTables(Pixels, seed);
        Machine = new NeuralMachine(OptionsFor(Pixels, audited));

        // Install in a stable order: relay, eyes, controllers, motors; then the wires.
        var core = Machine.Core;
        core.InstallProgram(Relay, DrawingProgram.Relay, pinned: true, provenance: "Drawing lesson: verdict relay");
        for (int i = 0; i < Pixels; i++) core.InstallProgram(Eye(i), DrawingProgram.Relay, pinned: true, provenance: "Drawing lesson: eye relay");
        var controller = DrawingProgram.Controller;
        for (int i = 0; i < Pixels; i++) core.InstallProgram(Controller(i), controller, pinned: true, provenance: "Drawing lesson: controller");
        for (int i = 0; i < Pixels; i++) core.InstallProgram(Motor(i), DrawingProgram.Motor(Tables[i]), pinned: true, provenance: "Drawing lesson: motor");
        for (int i = 0; i < Pixels; i++)
        {
            core.Connect(Eye(i), Controller(i), 1f);
            core.Connect(Controller(i), Motor(i), 1f);
            if (sight) core.Connect(Motor(i), Controller(i), 1f);
            core.Connect(Relay, Controller(i), 1f);
        }
        core.Freeze();
        Wires = Machine.GetStatistics().ActiveSynapses;
        if (Wires != (sight ? 4 : 3) * Pixels) throw new DrawingFaultException($"The machine holds {Wires} wires, not {(sight ? 4 : 3) * Pixels}.");
        if (Audited) auditSeen = Machine.ReadAudit().Count;
    }

    /// <summary>The largest number of events one round can deliver.</summary>
    public int MaximumEvents(string kind) => kind switch
    {
        "show" => (Sight ? 4 : 3) * Pixels,
        "wrong" => 1 + (Sight ? 3 : 2) * Pixels,
        _ => 1 + Pixels,
    };

    /// <summary>How many more rounds of each kind the audit can hold, with the engine's per-event reservations.</summary>
    public bool HasHeadroom(string kind) =>
        !Audited || auditSeen + MaximumEvents(kind) + Machine.Options.InstructionBudget + 2 + Pixels + 8 <= Machine.Options.MaximumAuditRecords;

    public Round Show(string picture, int number)
    {
        if (picture.Length != Pixels) throw new PlaygroundRuleException("bad-picture", $"A picture on this board has {Pixels} pixels.");
        var codes = new byte[Pixels];
        for (int i = 0; i < Pixels; i++)
        {
            int c = picture[i] - '0';
            if (c is < 0 or > 3) throw new PlaygroundRuleException("bad-picture", "Each pixel is off, red, yellow or green.");
            codes[i] = (byte)(DrawingProgram.EyeBase + c);
        }
        return Run("show", number, env => { for (int i = 0; i < Pixels; i++) env.Stimulate(Eye(i), codes[i]); });
    }

    public Round Verdict(bool right, int number) =>
        Run(right ? "right" : "wrong", number, env => env.Stimulate(Relay, right ? DrawingProgram.Right : DrawingProgram.Wrong));

    private Round Run(string kind, int number, Action<NeuralEnvironmentPort> inject)
    {
        if (Faulted) throw new DrawingFaultException(FaultMessage ?? "The machine stopped.");
        if (!HasHeadroom(kind))
            throw new PlaygroundRuleException("record-full",
                "This machine's record book is full, so it stops here instead of losing evidence. Start a fresh machine to keep going.");
        if (Machine.GetStatistics().PendingSpikes != 0) throw new DrawingFaultException("The machine still had events waiting.");

        var capture = Stopwatch.StartNew();
        var before = Machine.GetStatistics();
        var ctlBefore = ReadControllers();
        var boardBefore = ReadBoard();
        capture.Stop();

        var compute = Stopwatch.StartNew();
        long start = Machine.CurrentTick;
        var queue = new List<int>();
        try
        {
            inject(Machine.Environment);
            while (Machine.GetStatistics().PendingSpikes > 0)
            {
                if (queue.Count >= 8) throw new DrawingFaultException("The network did not settle within eight ticks.");
                Machine.RunUntil(Machine.CurrentTick + 1);
                queue.Add(Machine.GetStatistics().PendingSpikes);
            }
        }
        catch (InvalidOperationException ex) when (ex is not PlaygroundRuleException)
        {
            Faulted = true; FaultMessage = ex.Message;
            throw new DrawingFaultException(ex.Message);
        }
        compute.Stop();

        capture.Start();
        var after = Machine.GetStatistics();
        Delivery[]? deliveries = null;
        if (Audited)
        {
            var audit = Machine.ReadAudit();
            deliveries = audit.Skip(auditSeen).Where(r => r.Operation == "activation").Select(Parse).ToArray();
            auditSeen = audit.Count;
        }
        var ctlAfter = ReadControllers();
        var boardAfter = ReadBoard();
        capture.Stop();
        if (after.Faults != before.Faults)
        {
            Faulted = true; FaultMessage = "A neuron faulted while running its program.";
            throw new DrawingFaultException(FaultMessage);
        }
        return new Round
        {
            Number = number, Kind = kind, StartTick = start, EndTick = Machine.CurrentTick, Ticks = queue.Count,
            Before = before, After = after, Deliveries = deliveries,
            ControllersBefore = ctlBefore, ControllersAfter = ctlAfter, BoardBefore = boardBefore, BoardAfter = boardAfter,
            QueueAfterTick = queue.ToArray(), ComputeMs = compute.Elapsed.TotalMilliseconds, CaptureMs = capture.Elapsed.TotalMilliseconds,
        };
    }

    /// <summary>
    /// A round without evidence capture, for timing: inject, drain, and nothing else. Only unaudited machines use it.
    /// </summary>
    internal int Bare(byte[]? eyeCodes, byte verdict)
    {
        if (Audited) throw new InvalidOperationException("Timed rounds run on unaudited machines.");
        var env = Machine.Environment;
        if (eyeCodes != null) for (int i = 0; i < Pixels; i++) env.Stimulate(Eye(i), eyeCodes[i]);
        else env.Stimulate(Relay, verdict);
        int ticks = 0;
        while (Machine.GetStatistics().PendingSpikes > 0)
        {
            if (++ticks > 8) throw new DrawingFaultException("The network did not settle within eight ticks.");
            Machine.RunUntil(Machine.CurrentTick + 1);
        }
        return ticks;
    }

    public static byte[] EyeCodes(string picture) => picture.Select(c => (byte)(DrawingProgram.EyeBase + (c - '0'))).ToArray();

    private static Delivery Parse(MachineAuditEntry row)
    {
        var fields = row.Detail.Split(';').Select(p => p.Split('=', 2)).Where(p => p.Length == 2).ToDictionary(p => p[0], p => p[1]);
        string? fault = fields.TryGetValue("fault", out var f) && f.Length > 0 ? f : null;
        return new Delivery(row.Tick, row.Actor, byte.Parse(fields["input"], CultureInfo.InvariantCulture),
            int.Parse(fields["instructions"], CultureInfo.InvariantCulture), !row.Success || fault != null, fault);
    }

    private byte[] ReadControllers()
    {
        var all = new byte[Pixels * ControllerRam];
        for (int i = 0; i < Pixels; i++)
        {
            var ram = Machine.ReadMemory(Controller(i));
            for (int k = ControllerRam; k < ram.Length; k++)
                if (ram[k] != 0) throw new DrawingFaultException($"Controller {Controller(i)} wrote outside RAM[0..5].");
            Array.Copy(ram, 0, all, i * ControllerRam, ControllerRam);
        }
        return all;
    }

    /// <summary>The board an outside spectator sees: RAM[0] of every motor.</summary>
    public byte[] ReadBoard()
    {
        var board = new byte[Pixels];
        for (int i = 0; i < Pixels; i++) board[i] = Machine.ReadMemory(Motor(i))[0];
        return board;
    }

    /// <summary>The board as a string: '-' for a light that never lit, otherwise the color code 0..3.</summary>
    public static string BoardText(byte[] board) =>
        new(board.Select(b => b == 0 ? '-' : (char)('0' + b - DrawingProgram.MotorBase)).ToArray());

    public static int Matches(byte[] board, string picture)
    {
        int n = 0;
        for (int i = 0; i < board.Length; i++)
            if (board[i] != 0 && board[i] - DrawingProgram.MotorBase == picture[i] - '0') n++;
        return n;
    }
}
