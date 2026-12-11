using System.Text;
using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Development-authored generic VM search rules, neutral I/O frame and finite instruction vocabulary.</summary>
public static class Experiment006SynthesisScaffold
{
    /// <summary>Generic independently sensed predicate; contains no Boolean combination of the two sensors.</summary>
    public const string Sensor = "READ R0\nCONST R1 127\nGT R0 R0 R1\nSEND R0\nHALT";
    /// <summary>Neutral source/correlation framing with three blank computation cells.</summary>
    public static byte[] Frame()
    {
        var framing = Experiment006Fixture.Receiver;
        framing = framing[..framing.LastIndexOf("LDR R0 4", StringComparison.Ordinal)];
        return new BytecodeAssembler().Assemble(framing +
            "LDR R0 4\nLDR R1 5\nCONST R2 0\nCONST R3 1\n" +
            string.Concat(Enumerable.Repeat("NOP\n", 12)) +
            "STR 0 R2\nCONST R0 1\nSTR 1 R0\ndone: HALT");
    }
    /// <summary>First of three fixed-width cells; the fourth branch destination is the output epilogue.</summary>
    public static int CellStart => Frame().Length - 22;

    /// <summary>Builds a generic constructor program. Only its executed instructions choose candidate bytes.</summary>
    public static string Learner(int seed)
    {
        var frame = Frame();
        if (frame.Length >= 192) throw new InvalidOperationException("Frame overlaps descriptor RAM.");
        var b = new StringBuilder("LDR R0 220\nJZ R0 initialize\nJMP search\ninitialize:\n");
        for (var i = 0; i < frame.Length; i++) b.AppendLine($"CONST R0 {frame[i]}\nSTR {i} R0");
        var descriptor = Experiment006CircuitFixture.Descriptor;
        for (var i = 0; i < descriptor.Length; i++) b.AppendLine($"CONST R0 {descriptor[i]}\nSTR {192 + i} R0");
        b.AppendLine($"CONST R0 {seed & 255}\nSTR 226 R0\nCONST R0 {((seed >> 8) + 1) & 255}\nSTR 227 R0\nCONST R0 1\nSTR 220 R0");
        b.AppendLine("""
            search:
            LDR R0 221
            CONST R1 4
            SUB R0 R1
            JZ R0 done
            LDR R0 222
            CONST R1 64
            GT R2 R1 R0
            JZ R2 done
            CONST R1 1
            ADD R0 R1
            STR 222 R0
            CONST R0 0
            STR 228 R0
            """);
        b.AppendLine($"CONST R0 {CellStart}\nSTR 229 R0\ncell:");
        // Four generic draws per cell: operation, destination, left/immediate/branch, right.
        for (var draw = 0; draw < 4; draw++)
        {
            b.AppendLine($"""
                LDR R0 226
                LDR R1 227
                STR 226 R1
                ADD R0 R1
                CONST R1 1
                ADD R0 R1
                STR 227 R0
                CONST R2 {(draw == 0 ? 32 : 64)}
                CONST R3 0
                divide_{draw}:
                GT R4 R2 R0
                JZ R4 subtract_{draw}
                JMP drawn_{draw}
                subtract_{draw}:
                SUB R0 R2
                CONST R1 1
                ADD R3 R1
                JMP divide_{draw}
                drawn_{draw}:
                STR {230 + draw} R3
                """);
        }
        b.AppendLine("LDR R6 229\nCONST R7 1\nLDR R0 230");
        for (var op = 0; op < 7; op++)
            b.AppendLine($"JZ R0 op_{op}\nCONST R1 1\nSUB R0 R1");
        b.AppendLine("JMP op_7");
        void Literal(int value) => b.AppendLine($"CONST R0 {value}\nSTI R6 R0\nADD R6 R7");
        void Operand(int address) => b.AppendLine($"LDR R0 {address}\nSTI R6 R0\nADD R6 R7");
        void Branch()
        {
            b.AppendLine($"LDR R0 232\nADD R0 R0\nADD R0 R0\nCONST R1 {CellStart}\nADD R0 R1\nSTI R6 R0\nADD R6 R7");
        }
        for (var op = 0; op < 8; op++)
        {
            b.AppendLine($"op_{op}:");
            switch (op)
            {
                case 0: for (var i = 0; i < 4; i++) Literal(0); break;
                case 1: Literal((byte)OpCode.Move); Operand(231); Operand(232); Literal(0); break;
                case 2: Literal((byte)OpCode.Add); Operand(231); Operand(232); Literal(0); break;
                case 3: Literal((byte)OpCode.Subtract); Operand(231); Operand(232); Literal(0); break;
                case 4: Literal((byte)OpCode.GreaterThan); Operand(231); Operand(232); Operand(233); break;
                case 5: Literal((byte)OpCode.LoadImmediate); Operand(231); Operand(232); Literal(0); break;
                case 6: Literal((byte)OpCode.JumpIfZero); Operand(231); Branch(); Literal(0); break;
                case 7: Literal((byte)OpCode.Jump); Branch(); Literal(0); Literal(0); break;
            }
            b.AppendLine("JMP next_cell");
        }
        b.AppendLine($"""
            next_cell:
            STR 229 R6
            LDR R0 228
            CONST R1 1
            ADD R0 R1
            STR 228 R0
            CONST R1 3
            SUB R0 R1
            JZ R0 propose
            JMP cell
            propose:
            CONST R0 {frame.Length}
            STAGE R0
            CONST R0 192
            CONST R1 {descriptor.Length}
            CBEGIN R0 R1 R2
            JZ R2 done
            CTRIAL R2 R3
            JZ R2 reject
            LDR R0 221
            GT R1 R3 R0
            JZ R1 reject
            CCOMMIT R1
            JZ R1 done
            STR 221 R3
            JMP done
            reject: CABORT
            done: HALT
            """);
        return b.ToString();
    }

    /// <summary>Compares edited opcode/operand/branch structure while masking constant-only changes.</summary>
    public static string Structure(byte[] code)
    {
        if (code.Length != Frame().Length) return Convert.ToHexString(code);
        var cells = code.AsSpan(CellStart, 12).ToArray();
        for (var i = 0; i < 12; i += 4) if (cells[i] == (byte)OpCode.LoadImmediate) cells[i + 2] = 0;
        return Convert.ToHexString(cells);
    }
}
