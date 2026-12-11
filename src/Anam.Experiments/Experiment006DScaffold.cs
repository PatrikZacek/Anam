using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Task-independent pre-freeze compiler. No solution table, training labels or reference-analysis result is accepted.</summary>
public static class Experiment006DScaffold
{
    /// <summary>Builds VM code for systematic or diversity-preserving search; seed initializes state only.</summary>
    public static byte[] Compile(string strategy, int seed)
    {
        if (strategy is not ("systematic" or "diversity")) throw new ArgumentException("Unknown policy.");
        var b = new Experiment006DVmEmitter();
        var frame = Experiment006SynthesisScaffold.Frame();
        b.Emit("LDR R0 209\nJZ R0 initialize\nJMP search\ninitialize:");
        // Newly installed neuron RAM is zero; skip zero literals, retaining the exact neutral frame.
        for (var i = 0; i < frame.Length; i++) if (frame[i] != 0) b.Set(i, frame[i]);
        var descriptor = Experiment006CircuitFixture.Descriptor;
        for (var i = 0; i < descriptor.Length; i++) if (descriptor[i] != 0) b.Set(192 + i, descriptor[i]);
        b.Set(210, seed % 149); b.Set(211, seed / 149 % 149); b.Set(212, seed / (149 * 149) % 149);
        b.Set(226, seed & 255); b.Set(227, seed >> 8 & 255); b.Set(209, 1);
        b.Emit("search: LDR R0 218\nCONST R1 4\nSUB R0 R1\nJZ R0 exhausted\nLDR R0 217\nJZ R0 generate\nJMP exhausted\ngenerate:");
        b.Increment16(216, 217);
        if (strategy == "systematic") Experiment006DTraversalEmitter.Emit(b); else Experiment006DMutationEmitter.Emit(b);
        EmitDecoder(b, frame.Length);
        b.Emit($"CONST R0 {frame.Length}\nSTAGE R0\nCONST R0 192\nCONST R1 {descriptor.Length}\nCBEGIN R0 R1 R2\nSTR 219 R2\nJZ R2 finish\nCTRIAL R2 R3\nSTR 219 R2\nSTR 220 R3\nJZ R2 reject");
        if (strategy == "diversity") Experiment006DMutationEmitter.RetainBank(b);
        b.Emit("select_global: LDR R0 218\nLDR R3 220\nGT R1 R3 R0\nJZ R1 reject\nCCOMMIT R1\nSTR 251 R1\nJZ R1 finish\nSTR 218 R3");
        b.Copy(213, 252, 3);
        b.Emit("JMP finish\nreject: CABORT\nfinish:");
        if (strategy == "diversity") Experiment006DMutationEmitter.AdvanceBranch(b);
        b.Emit("JMP done\nexhausted: CONST R0 1\nSTR 255 R0\ndone: HALT");
        return new BytecodeAssembler().Assemble(b.ToString(), 4096);
    }

    private static void EmitDecoder(Experiment006DVmEmitter b, int frameLength)
    {
        b.Emit($"encode: CONST R0 0\nSTR 228 R0\nCONST R0 {Experiment006SynthesisScaffold.CellStart}\nSTR 229 R0\nencode_cell: LDR R0 228\nCONST R1 213\nADD R0 R1\nLDI R0 R0\nLDR R6 229\nCONST R7 1\nJZ R0 cell_nop\nCONST R1 1\nSUB R0 R1");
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
                if (family == 3) { b.Emit("STR 233 R0\nMOV R0 R1"); b.DivideR0(4); }
                b.Emit("STR 231 R1\nSTR 232 R0");
            }
            else b.Emit("STR 232 R0");
            switch (family)
            {
                case 0: b.Literal((byte)OpCode.Move); b.Operand(231); b.Operand(232); b.Literal(0); break;
                case 1: b.Literal((byte)OpCode.Add); b.Operand(231); b.Operand(232); b.Literal(0); break;
                case 2: b.Literal((byte)OpCode.Subtract); b.Operand(231); b.Operand(232); b.Literal(0); break;
                case 3: b.Literal((byte)OpCode.GreaterThan); b.Operand(231); b.Operand(232); b.Operand(233); break;
                case 4: b.Literal((byte)OpCode.LoadImmediate); b.Operand(231); b.Operand(232); b.Literal(0); break;
                case 5: b.Literal((byte)OpCode.JumpIfZero); b.Operand(231); b.Branch(); b.Literal(0); break;
                case 6: b.Literal((byte)OpCode.Jump); b.Branch(); b.Literal(0); b.Literal(0); break;
            }
            b.Emit("JMP encoded_cell");
        }
        b.Emit("encoded_cell: STR 229 R6\nLDR R0 228\nCONST R1 1\nADD R0 R1\nSTR 228 R0\nCONST R1 3\nSUB R0 R1\nJZ R0 propose\nJMP encode_cell\npropose:");
    }
}
