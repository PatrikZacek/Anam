using System.Globalization;
using System.Text;
using Anam.Engine;

namespace Anam.Playground.Drawing;

/// <summary>
/// The programs of the drawing network, built from labeled source. Each pixel has an eye relay, a controller and a
/// motor. A shared verdict relay (neuron 0) fans one Wrong or Right out to every controller. Only the controller
/// learns: it remembers its target, the color it last saw, and one button choice per target color.
/// </summary>
public static class DrawingProgram
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // Display colors before wire encoding.
    public const byte Off = 0, Red = 1, Yellow = 2, Green = 3;

    // Wire symbols. Legacy transmission drops zero, so every symbol is nonzero.
    public const byte EyeBase = 1;      // 1..4 from an eye: off, red, yellow, green
    public const byte MotorBase = 5;    // 5..8 from a motor: visible off, red, yellow, green
    public const byte Wrong = 9, Right = 10;

    // Controller RAM.
    public const int TargetCell = 0, SeenCell = 5;

    /// <summary>The 100-byte controller fixture from the lesson's brief. A test checks the builder against it.</summary>
    public const string ReferenceHex =
        "0100020108060200010702190002010906020001070231000D02010406020001" +
        "07022B000500010B05000D0B00000858000A00000A0105050100070158002102" +
        "0002030104020302030306040203070455000202002200022102000203010402" +
        "0309020D";

    /// <summary>The controller program every pixel runs.</summary>
    private static readonly (byte[] Code, Dictionary<int, string> Labels) Built = BuildController();

    public static byte[] Controller => Built.Code.ToArray();

    /// <summary>Named locations in the controller program: its source map.</summary>
    public static IReadOnlyDictionary<int, string> ControllerLabels => Built.Labels;

    /// <summary>Eye relays and the verdict relay: READ, SEND, HALT.</summary>
    public static byte[] Relay { get; } = [(byte)OpCode.ReadSpike, 0, (byte)OpCode.Transmit, 0, (byte)OpCode.Halt];

    // Controller program offsets named in the lesson.
    public const int ComparePc = 55, BranchPc = 58, StorePc = 85, CommandPc = 88, SendPc = 97;

    /// <summary>
    /// One motor's program: it maps the incoming button through its own fixed permutation, keeps the visible color
    /// in RAM[0], sends it and halts. The table lives only in this motor's code; no controller can read it.
    /// </summary>
    public static byte[] Motor(IReadOnlyList<byte> table)
    {
        if (table.Count != 4 || table.Order().Select(x => (int)x).SequenceEqual([0, 1, 2, 3]) is false)
            throw new ArgumentException("A motor table is a permutation of 0..3.", nameof(table));
        const byte R0 = 0, R1 = 1, R2 = 2;
        var a = new Assembler();
        a.Emit(OpCode.ReadSpike, R0);
        a.Emit(OpCode.LoadImmediate, R1, 1);
        for (int c = 0; c < 3; c++)
        {
            a.Emit(OpCode.Subtract, R0, R1);
            a.Emit(OpCode.LoadImmediate, R2, (byte)(MotorBase + table[c]));
            a.JumpIfZero(R0, "out");
        }
        a.Emit(OpCode.LoadImmediate, R2, (byte)(MotorBase + table[3]));
        a.Label("out");
        a.Emit(OpCode.StoreMemory, 0, R2);
        a.Emit(OpCode.Transmit, R2);
        a.Emit(OpCode.Halt);
        var code = a.Done(out _);
        new BytecodeVerifier().Verify(code);
        return code;
    }

    /// <summary>
    /// Every motor's table, in row-major order, from one continuous unsigned 32-bit stream. Each table starts as
    /// [0,1,2,3]; for k = 3, 2, 1 the stream advances and entries k and j swap. Command c lights 5 + table[c − 1].
    /// </summary>
    public static byte[][] MotorTables(int pixels, uint seed)
    {
        var tables = new byte[pixels][];
        uint s = seed;
        for (int i = 0; i < pixels; i++)
        {
            byte[] t = [0, 1, 2, 3];
            for (int k = 3; k >= 1; k--)
            {
                s = unchecked(1664525u * s + 1013904223u);
                int j = (int)(((ulong)s * (uint)(k + 1)) >> 32);
                (t[k], t[j]) = (t[j], t[k]);
            }
            tables[i] = t;
        }
        return tables;
    }

    public static string ColorName(int code) => code switch
    {
        Off => "off",
        Red => "red",
        Yellow => "yellow",
        Green => "green",
        _ => "unknown",
    };

    /// <summary>A1 is the upper-left cell; columns are letters (A..Z, then AA..AF), rows are numbers.</summary>
    public static string CellName(int index, int side)
    {
        int x = index % side, y = index / side;
        string column = x < 26 ? ((char)('A' + x)).ToString() : "A" + (char)('A' + x - 26);
        return column + (y + 1).ToString(Inv);
    }

    // ── Pictures ──────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>The 8 × 8 heart: 0 off, 1 red, 2 yellow, 3 green.</summary>
    public const string Heart =
        "00000000" + "01200230" + "23123123" + "12312312" + "01231230" + "00123100" + "00012000" + "00000000";

    private static readonly int[] SmileMasks = [60, 66, 165, 129, 165, 153, 66, 60];

    /// <summary>The 8 × 8 smile: a lit pixel at x, y has color 1 + ((x + 2y + 5) mod 3).</summary>
    public static string Smile { get; } = BuildSmile();

    private static string BuildSmile()
    {
        var b = new StringBuilder(64);
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                b.Append((SmileMasks[y] >> (7 - x) & 1) == 1 ? (char)('0' + 1 + (x + 2 * y + 5) % 3) : '0');
        return b.ToString();
    }

    /// <summary>Scales a square picture by nearest-neighbor replication.</summary>
    public static string Scale(string picture, int side)
    {
        int from = (int)Math.Round(Math.Sqrt(picture.Length));
        if (from * from != picture.Length) throw new ArgumentException("A picture must be square.", nameof(picture));
        var b = new StringBuilder(side * side);
        for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
                b.Append(picture[y * from / side * from + x * from / side]);
        return b.ToString();
    }

    // ── Listing ──────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>One decoded instruction with its label, if any, and a plain-English reading.</summary>
    public sealed record Line(int Pc, string Label, string Bytes, string Text, string Plain);

    public static IReadOnlyList<Line> ControllerListing() => Listing(Controller, ControllerLabels, ControllerPlain);

    public static IReadOnlyList<Line> MotorListing(IReadOnlyList<byte> table) => Listing(Motor(table), new Dictionary<int, string>(), _ => "");

    private static IReadOnlyList<Line> Listing(byte[] program, IReadOnlyDictionary<int, string> labels, Func<int, string> plain)
    {
        var lines = new List<Line>();
        for (int pc = 0; pc < program.Length;)
        {
            var op = (OpCode)program[pc];
            int width = BytecodeVerifier.Width(op);
            var args = program.AsSpan(pc + 1, width - 1).ToArray();
            lines.Add(new Line(pc, labels.TryGetValue(pc, out var l) ? l : "", Convert.ToHexString(program, pc, width), Text(op, args, labels), plain(pc)));
            pc += width;
        }
        return lines;
    }

    internal static string Text(OpCode op, byte[] a, IReadOnlyDictionary<int, string>? labels = null)
    {
        string Target(int k) { int t = a[k] | (a[k + 1] << 8); return labels != null && labels.TryGetValue(t, out var l) ? $"{l} @{t}" : $"@{t}"; }
        return op switch
        {
            OpCode.Halt => "HALT",
            OpCode.Nop => "NOP",
            OpCode.ReadSpike => $"READ R{a[0]}",
            OpCode.Transmit => $"SEND R{a[0]}",
            OpCode.LoadImmediate => $"CONST R{a[0]} {a[1]}",
            OpCode.Add => $"ADD R{a[0]} R{a[1]}",
            OpCode.Subtract => $"SUB R{a[0]} R{a[1]}",
            OpCode.GreaterThan => $"GT R{a[0]} R{a[1]} R{a[2]}",
            OpCode.JumpIfZero => $"JZ R{a[0]} {Target(1)}",
            OpCode.Jump => $"JMP {Target(0)}",
            OpCode.LoadMemory => $"LDR R{a[0]} RAM[{a[1]}]",
            OpCode.StoreMemory => $"STR RAM[{a[0]}] R{a[1]}",
            OpCode.LoadIndirect => $"LDI R{a[0]} RAM[R{a[1]}]",
            OpCode.StoreIndirect => $"STI RAM[R{a[0]}] R{a[1]}",
            _ => op.ToString(),
        };
    }

    private static string ControllerPlain(int pc) => pc switch
    {
        0 => "Read the incoming signal",
        2 or 5 or 9 => "Is it a color (1–8)?",
        13 or 16 or 20 => "Is it the verdict Wrong (9)?",
        24 => "Right (10): change nothing and stay quiet",
        25 or 28 or 32 => "From my eye (1–4) or from my motor (5–8)?",
        36 => "Turn the motor's signal into a color code",
        39 => "Remember the color I saw",
        42 => "Stop: seeing is not answering",
        43 => "Remember the target color",
        46 => "Go and press my button for it",
        49 => "Recall the target color",
        52 => "Recall the color I saw",
        55 => "Compare them",
        58 => "The same color: keep my button",
        62 => "Look up my button for this target",
        65 or 68 => "Move to the next button",
        71 or 74 or 78 => "Past the fourth button?",
        82 => "Wrap around to the first button",
        85 => "Write down the new button",
        88 => "Look up my button for this target",
        91 or 94 => "Turn the choice into a button number",
        97 => "Press the button",
        99 => "Stop and wait",
        _ => "",
    };

    // ── Builder ──────────────────────────────────────────────────────────────────────────────────────────────

    private sealed class Assembler
    {
        private readonly List<byte> bytes = [];
        private readonly Dictionary<string, int> labels = [];
        private readonly List<(int At, string Label)> fixups = [];

        public void Label(string name) => labels.Add(name, bytes.Count);
        public void Emit(OpCode op, params byte[] args) { bytes.Add((byte)op); bytes.AddRange(args); }
        public void JumpIfZero(byte register, string label) { Emit(OpCode.JumpIfZero, register); Address(label); }
        public void Jump(string label) { Emit(OpCode.Jump); Address(label); }
        private void Address(string label) { fixups.Add((bytes.Count, label)); bytes.Add(0); bytes.Add(0); }

        public byte[] Done(out Dictionary<int, string> names)
        {
            var code = bytes.ToArray();
            foreach (var (at, label) in fixups)
            {
                code[at] = (byte)labels[label];
                code[at + 1] = (byte)(labels[label] >> 8);
            }
            names = labels.ToDictionary(p => p.Value, p => p.Key);
            return code;
        }
    }

    private static (byte[], Dictionary<int, string>) BuildController()
    {
        const byte R0 = 0, R1 = 1, R2 = 2, R3 = 3, R4 = 4;
        var a = new Assembler();

        a.Label("start");
        a.Emit(OpCode.ReadSpike, R0);
        a.Emit(OpCode.LoadImmediate, R1, 8);
        a.Emit(OpCode.GreaterThan, R2, R0, R1);
        a.JumpIfZero(R2, "color");                        // 1..8: a color
        a.Emit(OpCode.LoadImmediate, R1, Wrong);
        a.Emit(OpCode.GreaterThan, R2, R0, R1);
        a.JumpIfZero(R2, "wrong");                        // 9: wrong
        a.Emit(OpCode.Halt);                              // 10: right, nothing to do

        a.Label("color");
        a.Emit(OpCode.LoadImmediate, R1, 4);
        a.Emit(OpCode.GreaterThan, R2, R0, R1);
        a.JumpIfZero(R2, "target");                       // 1..4: the eye's target
        a.Emit(OpCode.Subtract, R0, R1);                  // 5..8 → 1..4: what my light shows
        a.Emit(OpCode.StoreMemory, SeenCell, R0);
        a.Emit(OpCode.Halt);

        a.Label("target");
        a.Emit(OpCode.StoreMemory, TargetCell, R0);
        a.Jump("command");

        a.Label("wrong");
        a.Emit(OpCode.LoadMemory, R0, TargetCell);
        a.Emit(OpCode.LoadMemory, R1, SeenCell);
        a.Emit(OpCode.Subtract, R1, R0);
        a.JumpIfZero(R1, "command");                      // I saw my target: keep my button
        a.Emit(OpCode.LoadIndirect, R2, R0);              // RAM[target] = my choice for this target
        a.Emit(OpCode.LoadImmediate, R3, 1);
        a.Emit(OpCode.Add, R2, R3);
        a.Emit(OpCode.LoadImmediate, R3, 3);
        a.Emit(OpCode.GreaterThan, R4, R2, R3);
        a.JumpIfZero(R4, "store");
        a.Emit(OpCode.LoadImmediate, R2, 0);
        a.Label("store");
        a.Emit(OpCode.StoreIndirect, R0, R2);

        a.Label("command");
        a.Emit(OpCode.LoadIndirect, R2, R0);
        a.Emit(OpCode.LoadImmediate, R3, 1);
        a.Emit(OpCode.Add, R2, R3);
        a.Emit(OpCode.Transmit, R2);
        a.Emit(OpCode.Halt);

        var code = a.Done(out var labels);
        new BytecodeVerifier().Verify(code);
        return (code, labels);
    }

    internal static string Num(long v) => v.ToString(Inv);
}
