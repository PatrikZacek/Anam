using System.Collections.Concurrent;
using System.Text;
using Anam.Engine;

namespace Anam.L2L;

/// <summary>Emits fixed ANAM assembler at construction. Inputs accepted at runtime are a cue or a subsequent outcome.</summary>
internal static class FeatureProgram
{
    private static readonly ConcurrentDictionary<(string Mode, int Bound), byte[]> Programs = new();
    private const int PolarityBound = 12;

    public static byte[] Get(string mode, int bound)
    {
        if (mode is not ("adaptive" or "last" or "accumulator" or "axis0" or "axis1" or "symmetric" or "fixed0" or "fixed1"))
            throw new ArgumentOutOfRangeException(nameof(mode));
        if (bound is < 1 or > 32) throw new ArgumentOutOfRangeException(nameof(bound));
        return Programs.GetOrAdd((mode, bound), key => Assemble(key.Mode, key.Bound));
    }

    // RAM[0] signed axis advantage. RAM[1:2] signed polarity votes.
    // RAM[3:6] signed votes per cue in legacy baselines. RAM[7:8] expert predictions
    // at the last cue. RAM[9:12] last cue, pending flag, and the two observed cue bits.
    private static byte[] Assemble(string mode, int bound)
    {
        var p = new StringBuilder();
        void Emit(string lines) => p.AppendLine(lines);
        Emit("""
            READ R0
            CONST R1 3
            GT R2 R0 R1
            JZ R2 cue
            CONST R1 4
            SUB R0 R1
            """);

        bool usesCueTable = mode is "last" or "accumulator";
        if (usesCueTable)
        {
            // R0 is the observed outcome. R3 points to the table slot selected by the previous cue.
            Emit("""
                LDR R3 9
                CONST R1 3
                ADD R3 R1
                """);
            if (mode == "last")
                Emit("""
                    CONST R2 255
                    JZ R0 last_store
                    CONST R2 1
                    last_store: STI R3 R2
                    """);
            else
            {
                Emit("LDI R2 R3");
                BoundedStep("table", 3, "R0");
                Emit("STI R3 R2");
            }
        }
        else
        {
            if (mode == "adaptive")
            {
                // Only differing pre-observation forecasts can credit one axis over the other.
                Emit("""
                    LDR R2 7
                    LDR R1 8
                    SUB R1 R2
                    JZ R1 reg_finished
                    SUB R2 R0
                    CONST R1 1
                    JZ R2 reg_load
                    CONST R1 0
                    reg_load: LDR R2 0
                    """);
                BoundedStep("axis_credit", bound, "R1");
                Emit("STR 0 R2\nreg_finished: NOP");
            }
            UpdateExpert(0);
            UpdateExpert(1);
        }
        Emit("CONST R1 0\nSTR 10 R1\nHALT");
        Emit("""
            cue: STR 9 R0
            CONST R1 1
            STR 10 R1
            GT R2 R0 R1
            STR 11 R2
            SUB R0 R2
            SUB R0 R2
            STR 12 R0
            """);
        if (usesCueTable)
        {
            Emit("""
                LDR R3 9
                CONST R1 3
                ADD R3 R1
                LDI R2 R3
                CONST R1 128
                ADD R2 R1
                GT R0 R2 R1
                """);
        }
        else
        {
            Forecast(0);
            Forecast(1);
            if (mode is "axis0" or "axis1")
                Emit($"LDR R0 {(mode == "axis0" ? 7 : 8)}");
            else
            {
                // |votes0| + signed prior versus |votes1|. Translation by 64 avoids unsigned overflow.
                Margin(0, "R4");
                Margin(1, "R5");
                Emit("CONST R3 64\nADD R4 R3\nADD R5 R3");
                if (mode == "adaptive") Emit("LDR R3 0\nADD R4 R3");
                if (mode is "fixed0" or "fixed1")
                    Emit($"CONST R3 {bound}\n{(mode == "fixed0" ? "ADD" : "SUB")} R4 R3");
                Emit("""
                    GT R2 R5 R4
                    JZ R2 select_zero
                    LDR R0 8
                    JMP emit
                    select_zero: LDR R0 7
                    """);
            }
        }
        Emit("emit: SEND R0\nHALT");
        return new BytecodeAssembler().Assemble(p.ToString(), 4096);

        // Update the signed estimate of outcome XOR axis bit in R2 by one vote.
        // R0 must retain the outcome throughout both expert updates.
        void UpdateExpert(int axis)
        {
            Emit($"LDR R1 {11 + axis}\nSUB R1 R0\nLDR R2 {1 + axis}");
            BoundedStep($"expert{axis}", PolarityBound, "R1");
            Emit($"STR {1 + axis} R2");
        }

        // direction == 0 decrements, any nonzero increments. R3 (table address) is preserved.
        void BoundedStep(string label, int max, string direction)
        {
            Emit($"""
                JZ {direction} {label}_down
                CONST R6 {max}
                SUB R6 R2
                JZ R6 {label}_done
                CONST R6 1
                ADD R2 R6
                JMP {label}_done
                {label}_down: CONST R6 {256 - max}
                SUB R6 R2
                JZ R6 {label}_done
                CONST R6 1
                SUB R2 R6
                {label}_done: NOP
                """);
        }

        // With no polarity evidence either expert outputs zero (including the first new-task cue).
        void Forecast(int axis)
        {
            Emit($"""
                LDR R2 {1 + axis}
                CONST R0 0
                JZ R2 forecast{axis}_done
                LDR R0 {11 + axis}
                CONST R1 128
                GT R3 R2 R1
                JZ R3 forecast{axis}_flip
                JMP forecast{axis}_done
                forecast{axis}_flip: CONST R3 1
                SUB R3 R0
                MOV R0 R3
                forecast{axis}_done: STR {7 + axis} R0
                """);
        }

        void Margin(int axis, string dest)
        {
            Emit($"""
                LDR {dest} {1 + axis}
                CONST R1 128
                GT R2 {dest} R1
                JZ R2 margin{axis}_done
                CONST R3 0
                SUB R3 {dest}
                MOV {dest} R3
                margin{axis}_done: NOP
                """);
        }
    }
}
