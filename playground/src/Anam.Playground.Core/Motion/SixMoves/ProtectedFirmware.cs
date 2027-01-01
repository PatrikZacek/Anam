using Anam.Engine;

namespace Anam.Playground.Motion.SixMoves;

// Private RAM: 32 challenger pending, 33 its cue, 34 displaced byte, 35 lead,
// 36 cue whose instruction ran last, 37 latest random byte.
// 38 and 39 count misses still tolerated for input 0 and 1, initially zero.
// The program is the only place where the two learned commands are stored.
internal static class ProtectedFirmware
{
    internal const int Grace = 3, Counter = 38;

    static string Source(byte a, byte b) => $"""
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
        CONST R4 {Firmware.Lead}
        SUB R4 R5
        JZ R4 accept
        HALT
        accept: STR 32 R4
        JMP incumbent
        lose: JZ R5 revert
        SUB R5 R6
        STR 35 R5
        HALT
        revert: STR 32 R1
        NOP
        LDR R4 34
        JMP write
        incumbent: CONST R7 {Counter}
        ADD R7 R2
        JZ R1 missed
        CONST R5 {Grace}
        STI R7 R5
        HALT
        missed: LDI R5 R7
        JZ R5 challenge
        CONST R6 1
        SUB R5 R6
        STI R7 R5
        HALT
        challenge: CONST R6 1
        STR 32 R6
        STR 33 R2
        STR 35 R1
        PEEK R3 one
        JZ R2 zero
        JMP keep
        zero: PEEK R3 zeroValue
        keep: STR 34 R3
        LDR R4 37
        write: JZ R2 left
        POKE one R4
        HALT
        left: POKE zeroValue R4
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
        one: CONST R5 {b}
        STR 1 R5
        HALT
        zeroCue: STR 36 R0
        zeroValue: CONST R5 {a}
        STR 1 R5
        HALT
        """;

    // Locate the two editable operands even if the command bytes coincide.
    // The assembler resolves PEEK and POKE directly from the labels above.
    static readonly int[] Sites = FindSites();
    static int[] FindSites()
    {
        var asm = new BytecodeAssembler();
        byte[] zero = asm.Assemble(Source(0, 0), 256);
        byte[] tags = asm.Assemble(Source(1, 2), 256);
        int Site(byte tag) => Enumerable.Range(0, zero.Length).Single(i => zero[i] == 0 && tags[i] == tag);
        return [Site(1), Site(2)];
    }

    internal static (byte[] Code, int[] Sites) Build(byte a, byte b) =>
        (new BytecodeAssembler().Assemble(Source(a, b), 256), [.. Sites]);
}
