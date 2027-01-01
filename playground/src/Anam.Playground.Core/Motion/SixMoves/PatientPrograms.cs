using Anam.Engine;
using System.Text;

namespace Anam.Playground.Motion.SixMoves.Patient;

// The bytecode owns both the phase counter (32) and all persistent traces.
// The host clocks 0..2 on request, 3..4 on issue and 5..8 on response.
internal static class CerebellarPrograms
{
    static byte[] Assemble(params (int Phase, string Code)[] handlers)
    {
        var source = new StringBuilder("""
            LDR R7 32
            CONST R6 1
            ADD R6 R7
            CONST R5 8
            GT R4 R6 R5
            JZ R4 store
            CONST R6 0
            store: STR 32 R6

            """);
        int prev = 0;
        foreach (var (phase, _) in handlers)
        {
            if (phase > prev) source.AppendLine($"CONST R6 {phase - prev}\nSUB R7 R6");
            source.AppendLine($"JZ R7 phase{phase}");
            prev = phase;
        }
        source.AppendLine("HALT");
        foreach (var (phase, code) in handlers)
        {
            source.AppendLine($"phase{phase}:\n{code}");
            if (!code.EndsWith("HALT", StringComparison.Ordinal)) source.AppendLine("HALT");
        }
        return new BytecodeAssembler().Assemble(source.ToString(), 256);
    }

    // One direct-mapped bank per MCU. Keep the entire tag, so a collision
    // displaces an old entry but cannot silently substitute another context.
    // 33 = context, 34 = base of slot, 35 = intent, 36 = applied command.
    const string Index = """
        READ R0
        STR 33 R0
        CONST R1 31
        CONST R2 32
        fold: GT R3 R0 R1
        JZ R3 folded
        SUB R0 R2
        JMP fold
        folded: CONST R1 64
        ADD R0 R1
        STR 34 R0
        """;

    // Four 32-byte banks: tag, issued byte, last response and validity.
    // A SEND of 0 is observable. A missing prediction emits no packet.
    internal static readonly byte[] Forward = Assemble(
        (0, Index),
        (3, """
            READ R0
            STR 36 R0
            LDR R1 34
            LDI R2 R1
            LDR R3 33
            SUB R2 R3
            JZ R2 tag
            HALT
            tag: CONST R3 32
            ADD R1 R3
            LDI R2 R1
            SUB R2 R0
            JZ R2 action
            HALT
            action: ADD R1 R3
            LDI R2 R1
            ADD R1 R3
            LDI R4 R1
            JZ R4 none
            SEND R2
            none: HALT
            """),
        (5, """
            LDR R0 4
            JZ R0 cancel
            LDR R1 34
            CONST R2 32
            LDR R3 33
            STI R1 R3
            ADD R1 R2
            LDR R3 36
            STI R1 R3
            ADD R1 R2
            READ R3
            STI R1 R3
            ADD R1 R2
            STI R1 R0
            cancel: HALT
            """));

    // Four banks: context, intention, action, evidence (0/1/2).
    // Only the confirmation VM can advance evidence through the return wire.
    // R2 starts at zero on every invocation and is untouched by the dispatcher.
    internal static byte[] Procedure(int patience) => Assemble(
        (0, patience == 0 ? Index : "READ R0\nCONST R1 64\nADD R0 R1\nSTR 34 R0"),
        (1, patience == 0 ? Library1 : Patient1),
        (3, "READ R0\nSTR 36 R0"),
        (8, patience == 0 ? Library8 : $"""
            LDR R0 4
            JZ R0 discard
            READ R4
            LDR R1 34
            CONST R2 32
            ADD R1 R2
            LDR R3 35
            STI R1 R3
            ADD R1 R2
            LDR R3 36
            STI R1 R3
            ADD R1 R2
            LDR R5 37
            LDR R6 38
            SUB R6 R3
            JZ R6 known
            CONST R5 0
            known: CONST R6 2
            JZ R4 miss
            ADD R4 R5
            GT R4 R4 R6
            JZ R4 one
            CONST R4 {2 + patience}
            JMP save
            one: CONST R4 1
            JMP save
            miss: GT R7 R5 R6
            JZ R7 save
            CONST R4 1
            SUB R5 R4
            MOV R4 R5
            save: STI R1 R4
            CONST R5 1
            GT R6 R4 R5
            STR 1 R6
            discard: HALT
            """));
    const string Library1 = """
            READ R0
            STR 35 R0
            STR 37 R2
            LDR R1 34
            LDI R2 R1
            LDR R3 33
            SUB R2 R3
            JZ R2 sameTag
            HALT
            sameTag: CONST R3 32
            ADD R1 R3
            LDI R2 R1
            SUB R2 R0
            JZ R2 sameIntent
            HALT
            sameIntent: ADD R1 R3
            LDI R4 R1
            STR 38 R4
            ADD R1 R3
            LDI R5 R1
            STR 37 R5
            CONST R3 1
            GT R6 R5 R3
            JZ R6 unready
            SEND R4
            unready: HALT
            """;
    const string Patient1 = """
            READ R0
            STR 35 R0
            STR 37 R2
            LDR R1 34
            CONST R3 32
            ADD R1 R3
            LDI R2 R1
            SUB R2 R0
            JZ R2 sameIntent
            HALT
            sameIntent: ADD R1 R3
            LDI R4 R1
            STR 38 R4
            ADD R1 R3
            LDI R5 R1
            STR 37 R5
            CONST R3 1
            GT R6 R5 R3
            JZ R6 unready
            SEND R4
            unready: HALT
            """;
    const string Library8 = """
            LDR R0 4
            JZ R0 discard
            READ R4
            LDR R1 34
            CONST R2 32
            LDR R3 33
            STI R1 R3
            ADD R1 R2
            LDR R3 35
            STI R1 R3
            ADD R1 R2
            LDR R3 36
            STI R1 R3
            ADD R1 R2
            JZ R4 save
            LDR R5 37
            JZ R5 first
            LDR R5 38
            SUB R5 R3
            JZ R5 save
            first: CONST R4 1
            save: STI R1 R4
            CONST R5 1
            GT R6 R4 R5
            STR 1 R6
            discard: HALT
            """;

    // The interrupt arrives before the proposal, so an automatic action
    // can be interrupted without erasing a previously acquired procedure.
    internal static readonly byte[] Selector = Assemble(
        (0, "READ R0\nSTR 33 R0"),
        (2, """
            CONST R0 0
            STR 34 R0
            LDR R1 33
            JZ R1 check
            HALT
            check: LDR R2 4
            JZ R2 end
            STR 34 R2
            READ R3
            STR 1 R3
            CONST R4 1
            STR 0 R4
            SEND R3
            end: HALT
            """));

    // 33..34 latch presence and value BEFORE a later observation arrives.
    // Magnitude (35) and negative flag (36) preserve the full range -255..255.
    // Confidence receives one ordered vote from each comparator per observation.
    internal static byte[] Comparator(bool predictive, byte tolerance) => Assemble(
        (predictive ? 4 : 1, """
            LDR R0 4
            STR 33 R0
            STR 37 R2
            READ R1
            STR 34 R1
            """),
        (5, $"""
            LDR R0 4
            JZ R0 done
            LDR R0 33
            JZ R0 unknown
            READ R{(predictive ? 1 : 2)}
            LDR R{(predictive ? 2 : 1)} 34
            GT R3 R2 R1
            STR 36 R3
            JZ R3 positive
            SUB R2 R1
            MOV R1 R2
            JMP compare
            positive: SUB R1 R2
            compare: STR 35 R1
            CONST R2 {tolerance}
            GT R3 R1 R2
            STR 37 R3
            JZ R3 pass
            unknown: CONST R0 0
            pass: SEND R0
            done: HALT
            """));

    // Inputs arrive in stable sender order (intent before prediction).
    internal static readonly byte[] Confidence = Assemble(
        (6, "READ R0\nSTR 33 R0"),
        (7, """
            LDR R0 4
            JZ R0 cancel
            LDR R1 33
            JZ R1 publish
            READ R2
            ADD R1 R2
            publish: CONST R3 2
            STR 0 R3
            SEND R1
            CONST R3 3
            STR 0 R3
            SEND R1
            cancel: HALT
            """));

    // Only propose a known alternative when an override missed its intention.
    // Recommending the very action that failed would repeat a known error.
    // The correction carries its own context and intent, including valid zeros.
    internal static readonly byte[] Repair = Assemble(
        (0, "READ R0\nSTR 33 R0"),
        (1, "READ R0\nSTR 34 R0"),
        (3, """
            LDR R0 4
            STR 35 R0
            READ R1
            STR 36 R1
            """),
        (4, "READ R0\nSTR 37 R0"),
        (8, """
            STR 38 R0
            LDR R1 4
            JZ R1 done
            READ R2
            JZ R2 failed
            HALT
            failed: LDR R2 35
            JZ R2 done
            LDR R3 36
            LDR R4 37
            SUB R4 R3
            JZ R4 done
            STR 38 R2
            STR 1 R3
            done: HALT
            """));
}
