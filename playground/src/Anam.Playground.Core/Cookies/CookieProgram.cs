using System.Globalization;
using System.Security.Cryptography;
using Anam.Engine;

namespace Anam.Playground.Cookies;

/// <summary>What one of Pip's two arithmetic slots holds.</summary>
public enum SlotOp { Blank, Add, Subtract }

/// <summary>
/// Pip's trusted program: 157 bytes for one neuron. It is a fixture for this lesson, not part of the published
/// research. Three data events make an order (command token, quantity, tray). The tray event runs the slot the token
/// selects and stores the box in RAM[0]. A feedback event of 0 ("wrong") reads the selected slot's opcode with PEEK
/// and rewrites that slot through BEGIN, PATCH and COMMIT: blank becomes ADD, ADD becomes SUB, and SUB has nothing
/// left to try. A feedback event of 1 ("right") halts without touching the program.
/// </summary>
public static class CookieProgram
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // RAM layout.
    public const int Box = 0, Phase = 1, Token = 2, Quantity = 3;

    /// <summary>The slot for command token 1 (program offsets 55–57) and for token 2 (49–51).</summary>
    public const int SlotToken1 = 55, SlotToken2 = 49;

    /// <summary>The reference fixture from the lesson's brief, byte for byte. A test checks the builder against it.</summary>
    public const string ReferenceHex =
        "0E07010007070D00070052000D0A040107043E00020501050405070448000204" +
        "000B01040A01030A020205020507023700000000083A000000000B00000D0B02" +
        "000204010B01040D0B03000204020B01040D0A0202020501050205070266000F" +
        "033100086A000F03370007037A0002040406060304070680000D020304088300" +
        "02030511070293001231000312330005089B0012370003123900051306";

    /// <summary>Pip's factory program: both slots blank.</summary>
    public static byte[] Factory { get; } = Build(oneSlot: false);

    /// <summary>
    /// A control that keeps one slot for both commands: the hidden-order learner the two-page design replaces. It
    /// differs from <see cref="Factory"/> only in three jumps, which no longer look at the token.
    /// </summary>
    public static byte[] OneSlot { get; } = Build(oneSlot: true);

    /// <summary>Identifies the fixture a saved book belongs to.</summary>
    public static string FixtureId { get; } = "cookie-orders-v1:" + Convert.ToHexString(SHA256.HashData(Factory))[..12].ToLowerInvariant();

    public static int SlotOf(int token) => token switch
    {
        1 => SlotToken1,
        2 => SlotToken2,
        _ => throw new ArgumentOutOfRangeException(nameof(token)),
    };

    public static byte[] Encoding(SlotOp op) => op switch
    {
        SlotOp.Blank => [0x00, 0x00, 0x00],
        SlotOp.Add => [(byte)OpCode.Add, 0, 1],
        SlotOp.Subtract => [(byte)OpCode.Subtract, 0, 1],
        _ => throw new ArgumentOutOfRangeException(nameof(op)),
    };

    /// <summary>The slot's operation, or null when its three bytes are none of the three allowed encodings.</summary>
    public static SlotOp? Read(byte[] program, int slot)
    {
        var bytes = program.AsSpan(slot, 3);
        foreach (var op in Enum.GetValues<SlotOp>())
            if (bytes.SequenceEqual(Encoding(op))) return op;
        return null;
    }

    /// <summary>The factory program with the given slot contents. Verified by the engine's own verifier.</summary>
    public static byte[] WithSlots(SlotOp token1, SlotOp token2, byte[]? basis = null)
    {
        var program = (basis ?? Factory).ToArray();
        Encoding(token1).CopyTo(program, SlotToken1);
        Encoding(token2).CopyTo(program, SlotToken2);
        new BytecodeVerifier().Verify(program);
        return program;
    }

    /// <summary>
    /// Reads both slots of a program that must be the factory program apart from its slots, each holding one of the
    /// three allowed encodings. Anything else throws: the playground never runs other bytes on Pip.
    /// </summary>
    public static (SlotOp Token1, SlotOp Token2) Slots(byte[] program, byte[]? basis = null)
    {
        basis ??= Factory;
        if (program.Length != basis.Length) throw new InvalidOperationException($"Pip's program must be {basis.Length} bytes, not {program.Length}.");
        for (int i = 0; i < program.Length; i++)
            if (!InSlot(i) && program[i] != basis[i])
                throw new InvalidOperationException($"Byte {i} outside the two slots differs from the factory program.");
        var t1 = Read(program, SlotToken1) ?? throw new InvalidOperationException("The slot at 55–57 holds an unknown instruction.");
        var t2 = Read(program, SlotToken2) ?? throw new InvalidOperationException("The slot at 49–51 holds an unknown instruction.");
        return (t1, t2);
    }

    public static bool InSlot(int address) => address is >= SlotToken1 and < SlotToken1 + 3 or >= SlotToken2 and < SlotToken2 + 3;

    /// <summary>One decoded line of Pip's program.</summary>
    public sealed record Line(int Pc, int Length, string Bytes, string Text, string Plain);

    /// <summary>Decodes a program made of the instructions this fixture uses.</summary>
    public static IReadOnlyList<Line> Lines(byte[] program)
    {
        var lines = new List<Line>();
        for (int pc = 0; pc < program.Length;)
        {
            var op = (OpCode)program[pc];
            int width = BytecodeVerifier.Width(op);
            var a = program.AsSpan(pc + 1, width - 1).ToArray();
            lines.Add(new Line(pc, width, Convert.ToHexString(program, pc, width), Text(op, a), Plain(pc, op, a)));
            pc += width;
        }
        return lines;
    }

    internal static string Text(OpCode op, byte[] a)
    {
        int Addr(int k) => a[k] | (a[k + 1] << 8);
        return op switch
        {
            OpCode.Nop => "NOP",
            OpCode.Halt => "HALT",
            OpCode.ReadEventKind => $"KIND R{a[0]}",
            OpCode.ReadSpike => $"READ R{a[0]}",
            OpCode.LoadImmediate => $"CONST R{a[0]} {a[1]}",
            OpCode.Add => $"ADD R{a[0]} R{a[1]}",
            OpCode.Subtract => $"SUB R{a[0]} R{a[1]}",
            OpCode.GreaterThan => $"GT R{a[0]} R{a[1]} R{a[2]}",
            OpCode.JumpIfZero => $"JZ R{a[0]} @{Addr(1)}",
            OpCode.Jump => $"JMP @{Addr(0)}",
            OpCode.LoadMemory => $"LDR R{a[0]} {a[1]}",
            OpCode.StoreMemory => $"STR {a[0]} R{a[1]}",
            OpCode.ReadProgramByte => $"PEEK R{a[0]} @{Addr(1)}",
            OpCode.BeginEdit => "BEGIN",
            OpCode.Patch => $"PATCH @{Addr(0)} R{a[2]}",
            OpCode.Commit => $"COMMIT R{a[0]}",
            _ => op.ToString(),
        };
    }

    /// <summary>What each part of the factory layout does, in plain words. Slots are described by their contents.</summary>
    private static string Plain(int pc, OpCode op, byte[] a)
    {
        if (pc is >= SlotToken1 and < SlotToken1 + 3 || pc is >= SlotToken2 and < SlotToken2 + 3)
            return op switch
            {
                OpCode.Add => "Add the number on the card",
                OpCode.Subtract => "Take away the number on the card",
                OpCode.Nop => "Blank: leave the tray as it is",
                _ => "Unknown",
            };
        return pc switch
        {
            0 => "Is this an order or a verdict?",
            2 => "Read the incoming number",
            4 => "If it is an order, go to the order steps",
            8 => "If the verdict is wrong, go and fix the page",
            12 => "Right: keep everything as it is",
            13 or 16 or 20 or 23 or 26 => "Which part of the order is this?",
            30 or 33 => "The tray: the order is complete",
            36 => "Remember the number on the card",
            39 or 42 or 45 => "Open the page for this badge",
            52 => "Skip the other page",
            58 => "Pack the result",
            61 or 71 or 81 => "Wait for the next message",
            62 or 65 or 68 => "Note the badge",
            72 or 75 or 78 => "Note the number on the card",
            82 or 85 or 88 or 91 => "Which page was the last order on?",
            95 or 99 or 102 => "Look at the instruction on that page",
            106 => "If the line is blank, try Add",
            110 or 113 or 117 => "If it says Add, try Take away",
            121 => "Take away already: nothing left to try",
            122 or 125 => "Candidate: Add",
            128 => "Candidate: Take away",
            131 => "Start a private copy of the program",
            132 or 136 or 140 or 144 or 147 or 151 => "Pencil the candidate onto that page",
            155 => "Ask the machine to install the copy",
            _ => "",
        };
    }

    /// <summary>A tiny two-pass assembler with labels, so the layout below can name its locations.</summary>
    private sealed class Assembler
    {
        private readonly List<byte> bytes = [];
        private readonly Dictionary<string, int> labels = [];
        private readonly List<(int At, string Label, int Offset)> fixups = [];

        public void Label(string name) => labels.Add(name, bytes.Count);
        public void Emit(OpCode op, params byte[] args) { bytes.Add((byte)op); bytes.AddRange(args); }
        public void JumpIfZero(byte register, string label) { Emit(OpCode.JumpIfZero, register); Address(label, 0); }
        public void Jump(string label) { Emit(OpCode.Jump); Address(label, 0); }
        public void Peek(byte register, string label) { Emit(OpCode.ReadProgramByte, register); Address(label, 0); }
        public void Patch(string label, int offset, byte register) { Emit(OpCode.Patch); Address(label, offset); bytes.Add(register); }

        private void Address(string label, int offset) { fixups.Add((bytes.Count, label, offset)); bytes.Add(0); bytes.Add(0); }

        public byte[] Done()
        {
            var code = bytes.ToArray();
            foreach (var (at, label, offset) in fixups)
            {
                int target = labels[label] + offset;
                code[at] = (byte)target;
                code[at + 1] = (byte)(target >> 8);
            }
            return code;
        }
    }

    private static byte[] Build(bool oneSlot)
    {
        const byte R0 = 0, R1 = 1, R2 = 2, R3 = 3, R4 = 4, R5 = 5, R6 = 6, R7 = 7;
        var a = new Assembler();

        // Every activation: R7 = event kind (0 data, 1 feedback), R0 = the incoming byte.
        a.Emit(OpCode.ReadEventKind, R7);
        a.Emit(OpCode.ReadSpike, R0);
        a.JumpIfZero(R7, "data");
        a.JumpIfZero(R0, "wrong");
        a.Emit(OpCode.Halt);                                   // right: keep the program as it is

        // An order arrives as three data events; RAM[Phase] says which one this is.
        a.Label("data");
        a.Emit(OpCode.LoadMemory, R4, Phase);
        a.JumpIfZero(R4, "token");
        a.Emit(OpCode.LoadImmediate, R5, 1);
        a.Emit(OpCode.Subtract, R4, R5);
        a.JumpIfZero(R4, "quantity");

        // The tray: R0 = tray, R1 = quantity; the token chooses the slot.
        a.Emit(OpCode.LoadImmediate, R4, 0);
        a.Emit(OpCode.StoreMemory, Phase, R4);
        a.Emit(OpCode.LoadMemory, R1, Quantity);
        a.Emit(OpCode.LoadMemory, R2, Token);
        a.Emit(OpCode.Subtract, R2, R5);
        if (oneSlot) { a.Jump("slot1"); a.Emit(OpCode.Nop); }
        else a.JumpIfZero(R2, "slot1");
        a.Label("slot2");                                      // token 2's slot: 49–51
        a.Emit(OpCode.Nop); a.Emit(OpCode.Nop); a.Emit(OpCode.Nop);
        a.Jump("pack");
        a.Label("slot1");                                      // token 1's slot: 55–57
        a.Emit(OpCode.Nop); a.Emit(OpCode.Nop); a.Emit(OpCode.Nop);
        a.Label("pack");
        a.Emit(OpCode.StoreMemory, Box, R0);
        a.Emit(OpCode.Halt);

        a.Label("token");
        a.Emit(OpCode.StoreMemory, Token, R0);
        a.Emit(OpCode.LoadImmediate, R4, 1);
        a.Emit(OpCode.StoreMemory, Phase, R4);
        a.Emit(OpCode.Halt);

        a.Label("quantity");
        a.Emit(OpCode.StoreMemory, Quantity, R0);
        a.Emit(OpCode.LoadImmediate, R4, 2);
        a.Emit(OpCode.StoreMemory, Phase, R4);
        a.Emit(OpCode.Halt);

        // Wrong: look at the slot of the last order's token and try the next candidate.
        a.Label("wrong");
        a.Emit(OpCode.LoadMemory, R2, Token);
        a.Emit(OpCode.LoadImmediate, R5, 1);
        a.Emit(OpCode.Subtract, R2, R5);
        if (oneSlot) { a.Jump("peek1"); a.Emit(OpCode.Nop); }
        else a.JumpIfZero(R2, "peek1");
        a.Peek(R3, "slot2");
        a.Jump("check");
        a.Label("peek1");
        a.Peek(R3, "slot1");
        a.Label("check");
        a.JumpIfZero(R3, "tryAdd");
        a.Emit(OpCode.LoadImmediate, R4, (byte)OpCode.Add);
        a.Emit(OpCode.GreaterThan, R6, R3, R4);
        a.JumpIfZero(R6, "trySubtract");
        a.Emit(OpCode.Halt);                                   // already SUB: the search is exhausted
        a.Label("tryAdd");
        a.Emit(OpCode.LoadImmediate, R3, (byte)OpCode.Add);
        a.Jump("edit");
        a.Label("trySubtract");
        a.Emit(OpCode.LoadImmediate, R3, (byte)OpCode.Subtract);
        a.Label("edit");
        a.Emit(OpCode.BeginEdit);
        if (oneSlot) { a.Jump("edit1"); a.Emit(OpCode.Nop); }
        else a.JumpIfZero(R2, "edit1");
        a.Patch("slot2", 0, R3);                               // opcode
        a.Patch("slot2", 2, R5);                               // second operand: R1, the quantity
        a.Jump("commit");
        a.Label("edit1");
        a.Patch("slot1", 0, R3);
        a.Patch("slot1", 2, R5);
        a.Label("commit");
        a.Emit(OpCode.Commit, R6);

        var code = a.Done();
        new BytecodeVerifier().Verify(code);
        return code;
    }

    internal static string Hex(byte[] bytes) => Convert.ToHexString(bytes);
    internal static string Hex(byte[] bytes, int start, int length) => Convert.ToHexString(bytes, start, length);
    internal static string Num(int v) => v.ToString(Inv);
}
