using Anam.Cells;
using Anam.Engine;

namespace Anam.Playground.Motion.SixMoves;

internal enum Variant { A, B, C, D, E, F }

// Private RAM: 32 challenger pending, 33 its cue, 34 displaced byte, 35 lead,
// 36 cue whose instruction ran last, 37 latest random byte.
// The program is the only place where the two learned commands are stored.
internal static class Firmware
{
    internal const int Lead = 3, Pending = 32, Cue = 33, Displaced = 34;

    static string Source(int s0, int s1, byte a, byte b, Variant v) => $"""
        KIND R0
        JZ R0 data
        READ R1
        LDR R2 36
        LDR R3 32
        JZ R3 incumbent
        LDR R4 33
        SUB R4 R2
        JZ R4 judge
        end: HALT
        judge: LDR R5 35
        CONST R6 1
        JZ R1 lose
        ADD R5 R6
        STR 35 R5
        CONST R4 {Lead}
        SUB R4 R5
        JZ R4 accept
        HALT
        accept: STR 32 R4
        HALT
        lose: JZ R5 revert
        SUB R5 R6
        STR 35 R5
        HALT
        revert: STR 32 R1
        {(v == Variant.D ? "HALT" : "NOP")}
        LDR R4 34
        JMP write
        incumbent: JZ R1 challenge
        HALT
        challenge: CONST R6 {(v == Variant.E ? 0 : 1)}
        STR 32 R6
        STR 33 R2
        STR 35 R1
        PEEK R3 {s1}
        JZ R2 zero
        JMP keep
        zero: PEEK R3 {s0}
        keep: STR 34 R3
        LDR R4 37
        write: JZ R2 left
        POKE {s1} R4
        HALT
        left: POKE {s0} R4
        HALT
        data: LDR R3 4
        JZ R3 end
        SOURCE R1
        CONST R2 255
        SUB R2 R1
        READ R0
        JZ R2 cue
        STR 37 R0
        HALT
        cue: JZ R0 zeroCue
        CONST R0 1
        STR 36 R0
        CONST R5 {b}
        STR 1 R5
        HALT
        zeroCue: STR 36 R0
        CONST R5 {a}
        STR 1 R5
        HALT
        """;

    internal static (byte[] Code, int[] Sites) Build(byte a, byte b, Variant v)
    {
        int s0 = 0, s1 = 0;
        byte[] code = [];
        for (int pass = 0; pass < 2; pass++)
        {
            code = new BytecodeAssembler().Assemble(Source(s0, s1, a, b, v), 256);
            // Only the two motor commands are loaded into R5.
            var at = Enumerable.Range(0, code.Length - 2)
                .Where(i => code[i] == (byte)OpCode.LoadImmediate && code[i + 1] == 5 &&
                            code[i + 3] == (byte)OpCode.StoreMemory && code[i + 4] == 1).ToArray();
            if (at.Length != 2) throw new InvalidDataException("Expected two edit sites");
            (s1, s0) = (at[0] + 2, at[1] + 2);
        }
        return (code, [s0, s1]);
    }
}
