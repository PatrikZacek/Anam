using System.Text.Json;
using Anam.Cells;
using Anam.Engine;
using Anam.Playground.Motion.SixMoves;
using Anam.Playground.Motion.SixMoves.Patient;

namespace Anam.Playground.Motion.Signs;

internal enum Arm { A, B, C, D, E, F, G }
// ANAM-039b: which neurons tolerate three negative reports after a success before they try a change.
internal enum Shield { None, Planner, Arms, Both }

// Cell 0 chooses the plan, cells 1-4 learn the commands of M8-M11. All five run the
// unchanged 037 firmware, or the protected one of 039b where a shield covers them. Cells 5-9 relay independent random bytes. Learners are not connected.
internal sealed class Agent
{
    internal const int Units = 5;
    readonly int[][] sites;
    CellNetwork net;
    Agent(CellNetwork n, int[][] s) { net = n; sites = s; }

    static int[] Sites(int k, Shield s) => Code(k, 0, 0, s).Sites;
    static (byte[] Code, int[] Sites) Code(int k, byte a, byte b, Shield s) =>
        s == Shield.Both || s == (k == 0 ? Shield.Planner : Shield.Arms) ? ProtectedFirmware.Build(a, b) : Firmware.Build(a, b, Variant.A);

    internal static Agent Create(byte[] birth, Shield shield = Shield.None)
    {
        var n = new CellNetwork(instructionBudget: 64, fixedWiring: true);
        var sites = new int[Units][];
        for (int k = 0; k < Units; k++)
        {
            var (code, s) = Code(k, birth[2 * k], birth[2 * k + 1], shield);
            sites[k] = s;
            n.Add(CellKind.Neuron, code, 1L << 40, k);
        }
        for (int k = 0; k < Units; k++)
        {
            n.Add(CellKind.Neuron, new BytecodeAssembler().Assemble(
                "LDR R1 4\nJZ R1 end\nREAD R0\nSEND R0\nend: HALT", 256), 1L << 40);
            n.Connect(k, k + Units);
        }
        return new(n, sites);
    }

    void Step(params CellInput[] input)
    {
        foreach (var e in net.Step(input).Events)
            if (e.Kind is "fault" or "overflow") throw new InvalidDataException("VM " + e.Kind);
    }
    internal void Random(byte[] fresh)
    {
        Step(Enumerable.Range(0, Units).Select(k => new CellInput(Units + k, fresh[k])).ToArray());
        Step();
    }
    // The whole output byte; its lowest bit is the plan.
    internal byte Plan(int cue) { Step(new CellInput(0, (byte)(255 * cue))); return net.Inspect(0).Motor!.Value; }
    internal Command Act(int input)
    {
        byte v = (byte)(255 * input);
        Step(new(1, v), new(2, v), new(3, v), new(4, v));
        return new(net.Inspect(1).Motor!.Value, net.Inspect(2).Motor!.Value, net.Inspect(3).Motor!.Value, net.Inspect(4).Motor!.Value);
    }
    // null means that the plan neuron takes no part in this variant.
    internal void Feedback(bool? plan, bool left, bool right)
    {
        static CellInput Bit(int k, bool b) => new(k, b ? (byte)1 : (byte)0, Feedback: true);
        var input = new List<CellInput> { Bit(1, left), Bit(2, left), Bit(3, right), Bit(4, right) };
        if (plan is bool p) input.Add(Bit(0, p));
        Step(input.ToArray());
    }

    internal string Image() => JsonSerializer.Serialize(net.Capture());
    internal NetworkState Capture() => net.Capture();
    internal static Agent Restore(NetworkState image, Shield shield = Shield.None) =>
        new(CellNetwork.Restore(image), Enumerable.Range(0, Units).Select(k => Sites(k, shield)).ToArray());
    // What each position holds right now, a change under test included.
    internal byte Current(int k, int input) => net.Inspect(k).Program[sites[k][input]];
    internal int Lead(int k) => net.Inspect(k).Ram[35];
    internal int Allowance(int k, int input) => net.Inspect(k).Ram[ProtectedFirmware.Counter + input];
    // The input whose change is under test, and the byte that change displaced.
    internal (int Input, byte Old) Test(int k) { var ram = net.Inspect(k).Ram; return (ram[Firmware.Cue], ram[Firmware.Displaced]); }
    // A report for the planner alone. The joints hear nothing and keep their commands.
    internal void TellPlanner(bool success) => Step(new CellInput(0, success ? (byte)1 : (byte)0, Feedback: true));
    internal Agent Copy() => new(CellNetwork.Restore(JsonSerializer.Deserialize<NetworkState>(Image())!), sites);
    internal bool Pending(int k) => net.Inspect(k).Ram[Firmware.Pending] != 0;
    // Two bytes per neuron: input 0, input 1.
    internal byte[] Commands() => Enumerable.Range(0, 2 * Units).Select(i => net.Inspect(i / 2).Program[sites[i / 2][i % 2]]).ToArray();
    internal string Program(int k) => Convert.ToHexString(net.Inspect(k).Program);
    internal string Programs() => string.Concat(Enumerable.Range(0, Units).Select(Program));

    // Exam copy with every change still under test put back to its stored byte.
    internal Agent Accepted()
    {
        var x = Copy();
        var s = x.net.Capture();
        var cells = s.Cells.ToArray();
        for (int k = 0; k < Units; k++)
        {
            var ram = cells[k].Ram.ToArray();
            if (ram[Firmware.Pending] == 0) continue;
            var program = cells[k].Program.ToArray();
            program[sites[k][ram[Firmware.Cue]]] = ram[Firmware.Displaced];
            ram[Firmware.Pending] = 0;
            cells[k] = cells[k] with { Program = program, Ram = ram };
        }
        x.net = CellNetwork.Restore(s with { Cells = cells });
        return x;
    }
}

// The image of one comparison circuit, in the form the study stored.
internal sealed record PathState(byte Tolerance, NetworkState Network);

// Four cerebella with the library's rule: x and y of the left hand, x and y of the right hand.
// They see the intended place, the issued command and the measured hand. They never
// see the cue, the reward or which place is correct. Their routines are not used here.
internal sealed class Senses
{
    const int LibraryRule = 0;
    Cerebellum[] path = Enumerable.Range(0, 4).Select(_ => new Cerebellum(SixMoves.Body.Tolerance, LibraryRule)).ToArray();

    internal (bool Left, bool Right) Judge(int place, Command c, Hands seen)
    {
        var want = SixMoves.Body.Goals[place];
        bool Axis(int i, byte intent, byte command, byte observed)
        {
            path[i].Open((byte)place, intent);
            path[i].Issue(command);
            return Math.Abs(path[i].Complete(observed).IntentError) <= SixMoves.Body.Tolerance;
        }
        bool lx = Axis(0, want.LX, c.M8, seen.LX), ly = Axis(1, want.LY, c.M9, seen.LY);
        bool rx = Axis(2, want.RX, c.M10, seen.RX), ry = Axis(3, want.RY, c.M11, seen.RY);
        return (lx && ly, rx && ry);
    }
    internal PathState[] Capture() => path.Select(p => p.Capture()).Select(s => new PathState(s.Tolerance, s.Network)).ToArray();
    internal string Image() => JsonSerializer.Serialize(Capture());
    internal static Senses Restore(PathState[] image) => new() { path = image.Select(s => new Cerebellum(new PatientState(s.Tolerance, LibraryRule, s.Network))).ToArray() };
}
