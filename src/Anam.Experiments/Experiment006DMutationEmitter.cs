namespace Anam.Experiments;

/// <summary>Compiles four-bank structural exploration with bounded exact recent-genome duplicate checks.</summary>
internal static class Experiment006DMutationEmitter
{
    public static void Emit(Experiment006DVmEmitter b)
    {
        b.Set(245, 0);
        b.Emit("mutate:");
        b.Increment16(238, 239);
        // Copy the selected bank; lower-scoring local branches never overwrite the installed global best.
        BankAddress(b);
        b.Emit("CONST R7 213");
        for (var i = 0; i < 3; i++) b.Emit("LDI R0 R6\nSTI R7 R0\nCONST R1 1\nADD R6 R1\nADD R7 R1");
        b.Emit("LDR R0 224\nLDR R1 225\nADD R0 R1");
        b.DivideR0(3); b.Emit("STR 246 R0\nCONST R1 213\nADD R0 R1\nSTR 247 R0\nLDR R0 225");
        for (var i = 0; i < 7; i++) b.Emit($"JZ R0 mutation_{i}\nCONST R1 1\nSUB R0 R1");
        b.Emit("JMP mutation_7");
        b.Emit("mutation_0:"); RandomToken(b); StoreSelected(b); b.Emit("JMP check_recent");
        b.Emit("mutation_1:");
        b.Emit("LDR R6 247\nLDI R0 R6");
        var ranges = new (int Low, int High)[] { (0,1),(1,17),(17,33),(33,49),(49,113),(113,129),(129,145),(145,149) };
        for (var i = 0; i < ranges.Length; i++)
        {
            var (lo, hi) = ranges[i]; var next = b.Label("operand_range");
            b.Emit($"CONST R1 {hi}\nGT R2 R1 R0\nJZ R2 {next}\nCONST R2 1\nADD R0 R2\nMOV R2 R0\nSUB R2 R1\nJZ R2 {next}_wrap\nJMP {next}_store\n{next}_wrap: CONST R0 {lo}\n{next}_store: STI R6 R0\nJMP check_recent\n{next}:");
        }
        b.Emit("JMP check_recent\nmutation_2: LDR R0 213\nLDR R1 214\nSTR 213 R1\nSTR 214 R0\nJMP check_recent");
        b.Emit("mutation_3: LDR R0 214\nLDR R1 215\nSTR 214 R1\nSTR 215 R0\nJMP check_recent");
        b.Emit("mutation_4:"); RandomToken(b); b.Emit("STR 213 R0"); RandomToken(b); b.Emit("STR 215 R0\nJMP check_recent");
        b.Emit("mutation_5:"); RandomToken(b); b.DivideR0(20); b.Emit("CONST R1 129\nADD R0 R1"); StoreSelected(b); b.Emit("JMP check_recent");
        b.Emit("mutation_6:");
        for (var i = 0; i < 3; i++) { RandomToken(b); b.Emit($"STR {213 + i} R0"); }
        b.Emit("JMP check_recent\nmutation_7:");
        b.Emit("LDR R0 224\nCONST R1 1\nADD R0 R1\nCONST R1 4\nMOV R2 R0\nSUB R2 R1\nJZ R2 donor_zero\nJMP donor_ready\ndonor_zero: CONST R0 0\ndonor_ready: MOV R1 R0\nADD R0 R0\nADD R0 R1\nCONST R1 180\nADD R0 R1\nLDR R1 246\nADD R0 R1\nLDI R0 R0");
        StoreSelected(b);
        b.Emit("check_recent: CONST R0 0\nSTR 236 R0\nscan_recent: LDR R0 236\nLDR R1 223\nSUB R1 R0\nJZ R1 remember\nMOV R1 R0\nADD R0 R0\nADD R0 R1\nCONST R1 132\nADD R0 R1\nMOV R6 R0");
        for (var i = 0; i < 3; i++)
            b.Emit($"LDI R0 R6\nLDR R1 {213 + i}\nSUB R0 R1\nJZ R0 recent_equal_{i}\nJMP scan_next\nrecent_equal_{i}: CONST R1 1\nADD R6 R1");
        b.Increment16(240, 241);
        b.Emit("LDR R0 245\nCONST R1 1\nADD R0 R1\nSTR 245 R0\nCONST R1 4\nSUB R0 R1\nJZ R0 finish\nJMP mutate");
        b.Emit("scan_next: LDR R0 236\nCONST R1 1\nADD R0 R1\nSTR 236 R0\nJMP scan_recent");
        b.Emit("remember: LDR R0 222\nMOV R1 R0\nADD R0 R0\nADD R0 R1\nCONST R1 132\nADD R0 R1\nMOV R6 R0");
        for (var i = 0; i < 3; i++) b.Emit($"LDR R0 {213 + i}\nSTI R6 R0\nCONST R1 1\nADD R6 R1");
        b.ModAdd(222, 1, 16);
        b.Emit("LDR R0 223\nCONST R1 16\nGT R2 R1 R0\nJZ R2 encode\nCONST R1 1\nADD R0 R1\nSTR 223 R0\nJMP encode");
    }

    public static void RetainBank(Experiment006DVmEmitter b)
    {
        b.Emit("LDR R0 224\nCONST R1 205\nADD R0 R1\nMOV R6 R0\nLDI R1 R6\nLDR R2 220\nGT R0 R1 R2\nJZ R0 retain_bank\nJMP select_global\nretain_bank: STI R6 R2");
        BankAddress(b);
        for (var i = 0; i < 3; i++) b.Emit($"LDR R0 {213 + i}\nSTI R6 R0\nCONST R1 1\nADD R6 R1");
    }

    public static void AdvanceBranch(Experiment006DVmEmitter b)
    {
        b.ModAdd(224, 1, 4);
        b.Emit("LDR R0 224\nJZ R0 advance_mode\nJMP done\nadvance_mode:");
        b.ModAdd(225, 1, 8);
    }

    private static void StoreSelected(Experiment006DVmEmitter b) => b.Emit("LDR R6 247\nSTI R6 R0");

    private static void BankAddress(Experiment006DVmEmitter b)
        => b.Emit("LDR R0 224\nMOV R1 R0\nADD R0 R0\nADD R0 R1\nCONST R1 180\nADD R0 R1\nMOV R6 R0");

    private static void RandomToken(Experiment006DVmEmitter b)
    {
        var end = b.Label("weyl");
        b.Emit($"LDR R0 226\nMOV R2 R0\nCONST R1 55\nADD R0 R1\nSTR 226 R0\nGT R3 R2 R0\nLDR R0 227\nCONST R1 158\nADD R0 R1\nADD R0 R3\nSTR 227 R0\nCONST R1 149\nGT R2 R1 R0\nJZ R2 {end}_subtract\nJMP {end}\n{end}_subtract: SUB R0 R1\n{end}:");
    }
}
