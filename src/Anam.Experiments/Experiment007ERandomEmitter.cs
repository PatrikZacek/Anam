namespace Anam.Experiments;

/// <summary>Counter-indexed VM random opportunities; shared draw slots are independent of archive decisions.</summary>
internal static class Experiment007ERandomEmitter
{
    public static void Emit(Experiment006DVmEmitter b,int seed)
    {
        var initial=unchecked((ushort)(seed+0x7e01));
        b.Emit($"CONST R4 {initial&255}\nCONST R5 {initial>>8}\nLDR R7 135");
        for(var bit=7;bit>=0;bit--)
        {
            var label=b.Label("random_bit");
            b.Emit($"CONST R1 {1<<bit}\nGT R2 R1 R7\nJZ R2 {label}_add\nJMP {label}_end\n{label}_add: SUB R7 R1");
            Add(b,(0x9e37*(1<<bit))&65535);b.Emit($"{label}_end:");
        }
        b.Emit("LDR R0 136\nJZ R0 random_slots\nCONST R1 55\nADD R5 R1\nrandom_slots: CONST R6 160\nrandom_slot: MOV R0 R4\nADD R0 R5");
        b.DivideR0(149);b.Emit("STI R6 R0\nCONST R1 1\nADD R6 R1\nCONST R1 171\nMOV R0 R6\nSUB R0 R1\nJZ R0 random_ready");
        Add(b,0x7f4b);b.Emit("JMP random_slot\nrandom_ready:");
    }
    private static void Add(Experiment006DVmEmitter b,int n)=>b.Emit($"MOV R0 R4\nCONST R1 {n&255}\nADD R4 R1\nGT R2 R0 R4\nCONST R1 {n>>8}\nADD R5 R1\nADD R5 R2");
}
