using Anam.Engine;
namespace Anam.Experiments;
/// <summary>Unchanged canonical decoder with joint-policy scratch addresses.</summary>
internal static class Experiment007EDecoder
{
    public static void EmitDecoder(Experiment006DVmEmitter b, int frameLength)
    {
        b.Emit($"encode: CONST R0 0\nSTR 147 R0\nCONST R0 {Experiment006SynthesisScaffold.CellStart}\nSTR 148 R0\nencode_cell: LDR R0 147\nLDR R1 146\nADD R0 R1\nLDI R0 R0\nLDR R6 148\nCONST R7 1\nJZ R0 cell_nop\nCONST R1 1\nSUB R0 R1");
        var widths = new[] { 16, 16, 16, 64, 16, 16 };
        for (var family = 0; family < widths.Length; family++)
        {
            b.Emit($"CONST R1 {widths[family]}\nGT R2 R1 R0\nJZ R2 next_family_{family}\nJMP cell_{family}\nnext_family_{family}: SUB R0 R1");
        }
        b.Emit("JMP cell_6\ncell_nop:");
        for (var i = 0; i < 4; i++) b.Literal(0);
        b.Emit("JMP encoded_cell");
        for (var family = 0; family < 7; family++)
        {
            b.Emit($"cell_{family}:");
            if (family != 6)
            {
                b.DivideR0(4);
                if (family == 3) { b.Emit("STR 151 R0\nMOV R0 R1"); b.DivideR0(4); }
                b.Emit("STR 149 R1\nSTR 150 R0");
            }
            else b.Emit("STR 150 R0");
            switch (family)
            {
                case 0: b.Literal((byte)OpCode.Move); b.Operand(149); b.Operand(150); b.Literal(0); break;
                case 1: b.Literal((byte)OpCode.Add); b.Operand(149); b.Operand(150); b.Literal(0); break;
                case 2: b.Literal((byte)OpCode.Subtract); b.Operand(149); b.Operand(150); b.Literal(0); break;
                case 3: b.Literal((byte)OpCode.GreaterThan); b.Operand(149); b.Operand(150); b.Operand(151); break;
                case 4: b.Literal((byte)OpCode.LoadImmediate); b.Operand(149); b.Operand(150); b.Literal(0); break;
                case 5: b.Literal((byte)OpCode.JumpIfZero); b.Operand(149); b.Emit($"LDR R0 150\nADD R0 R0\nADD R0 R0\nCONST R1 {Experiment006SynthesisScaffold.CellStart}\nADD R0 R1\nSTI R6 R0\nADD R6 R7"); b.Literal(0); break;
                case 6: b.Literal((byte)OpCode.Jump); b.Emit($"LDR R0 150\nADD R0 R0\nADD R0 R0\nCONST R1 {Experiment006SynthesisScaffold.CellStart}\nADD R0 R1\nSTI R6 R0\nADD R6 R7"); b.Literal(0); b.Literal(0); break;
            }
            b.Emit("JMP encoded_cell");
        }
        b.Emit("encoded_cell: STR 148 R6\nLDR R0 147\nCONST R1 1\nADD R0 R1\nSTR 147 R0\nCONST R1 3\nSUB R0 R1\nJZ R0 propose\nJMP encode_cell\npropose:");
    }
}
