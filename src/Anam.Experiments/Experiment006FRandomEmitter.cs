namespace Anam.Experiments;

/// <summary>Version-one counter-indexed random opportunities, computed exclusively by ordinary VM instructions.</summary>
internal static class Experiment006FRandomEmitter
{
    public static void Emit(Experiment006DVmEmitter b, int seed, int domain = 1)
    {
        // w = seed + episode*0x9e37 + slot*0x7f4b + domain*0xb529 modulo 65536.
        // draw = ((low(w)+high(w)) modulo 256) modulo 149. This retains the
        // legacy biased projection; no cryptographic or independent-draw claim.
        var initial = unchecked((ushort)(seed + domain * 0xb529));
        b.Emit($"CONST R4 {initial & 255}\nCONST R5 {initial >> 8}\nLDR R7 216");
        for (var bit = 7; bit >= 0; bit--)
        {
            var label = b.Label("counter_bit");
            b.Emit($"CONST R1 {1 << bit}\nGT R2 R1 R7\nJZ R2 {label}_add\nJMP {label}_end\n{label}_add: SUB R7 R1");
            Add16(b, (0x9e37 * (1 << bit)) & 65535);
            b.Emit($"{label}_end:");
        }
        // Exactly 256 episodes are allowed: the high episode byte is zero or one.
        b.Emit("LDR R0 217\nJZ R0 counter_slots\nCONST R1 55\nADD R5 R1\ncounter_slots: CONST R6 164\ncounter_slot: MOV R0 R4\nADD R0 R5");
        b.DivideR0(149);
        b.Emit("STI R6 R0\nCONST R1 1\nADD R6 R1\nCONST R1 171\nMOV R0 R6\nSUB R0 R1\nJZ R0 counter_ready");
        Add16(b, 0x7f4b);
        b.Emit("JMP counter_slot\ncounter_ready:");
    }

    private static void Add16(Experiment006DVmEmitter b, int value)
        => b.Emit($"MOV R0 R4\nCONST R1 {value & 255}\nADD R4 R1\nGT R2 R0 R4\nCONST R1 {value >> 8}\nADD R5 R1\nADD R5 R2");
}
