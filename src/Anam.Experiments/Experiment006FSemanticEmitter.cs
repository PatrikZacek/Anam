namespace Anam.Experiments;
/// <summary>VM-only two-entry behavior archive, FIFO novelty retention and fragment construction.</summary>
internal static class Experiment006FSemanticEmitter
{
    // Entry (16 bytes): tokens[3], output/ready[8], score, evaluation id[2], instruction cost[2].
    // Presence implies successful isolated execution; IDs address full audit provenance.
    public static void Generate(Experiment006DVmEmitter b, string strategy, string condition)
    {
        for (var i=183;i<=190;i++) b.Set(i,0);
        b.Emit("LDR R0 225\nSTR 188 R0\nJZ R0 restart\nLDR R0 205\nJZ R0 restart");
        Random(b, 3); b.Emit("LDR R2 205"); ModVariable(b); b.Emit("STR 207 R0"); Address(b);
        for(var i=0;i<3;i++) b.Emit($"LDI R0 R6\nSTR {213+i} R0\nCONST R1 1\nADD R6 R1");
        b.Emit("CONST R1 9\nADD R6 R1\nLDI R0 R6\nSTR 183 R0\nCONST R1 1\nADD R6 R1\nLDI R0 R6\nSTR 184 R0\nLDR R0 207\nSTR 189 R0");
        Random(b, 4); b.DivideR0(3); b.Emit("STR 187 R0\nCONST R1 213\nADD R0 R1\nSTR 247 R0");
        b.Emit("LDR R0 225\nCONST R1 3\nSUB R0 R1\nJZ R0 recombine");
        if (strategy == "reuse" || condition == "no-mutation") b.Emit("JMP recombine");
        else {
            b.Emit("LDR R0 225\nCONST R1 1\nSUB R0 R1\nJZ R0 substitute\nLDR R0 213\nLDR R1 214\nSTR 213 R1\nSTR 214 R0\nJMP encode\nsubstitute:");
            Random(b, 6); b.Emit("LDR R6 247\nSTI R6 R0\nJMP encode");
        }
        b.Emit("recombine:");
        if(strategy == "novelty" || condition == "no-recombination") { Random(b, 6); b.Emit("LDR R6 247\nSTI R6 R0\nCONST R0 1\nSTR 188 R0\nJMP encode"); }
        else {
            b.Set(188,3); Random(b, 5); b.Emit("LDR R2 205"); ModVariable(b); Address(b);
            b.Emit("MOV R5 R6\nLDR R1 187\nADD R6 R1\nLDI R0 R6\nLDR R6 247\nSTI R6 R0\nCONST R1 12\nADD R5 R1\nLDI R0 R5\nSTR 185 R0\nCONST R1 1\nADD R5 R1\nLDI R0 R5\nSTR 186 R0\nJMP encode");
        }
        b.Emit("restart:"); b.Set(188,0); b.Set(183,0); b.Set(185,0);
        for(var i=0;i<3;i++){ Random(b, i); b.Emit($"STR {213+i} R0"); } b.Emit("JMP encode");
    }
    public static void Retain(Experiment006DVmEmitter b, bool novelty, bool fitnessDiversity)
    {
        b.Emit("LDR R0 171\nJZ R0 select_global");
        if(novelty) {
            b.Set(207,0);
            b.Emit("archive_scan: LDR R0 207\nLDR R1 205\nSUB R1 R0\nJZ R1 archive_insert"); Address(b);
            b.Emit("CONST R1 3\nADD R6 R1");
            for(var i=0;i<8;i++) b.Emit($"LDI R0 R6\nLDR R1 {173+i}\nSUB R0 R1\nJZ R0 equal_{i}\nJMP archive_next\nequal_{i}: CONST R1 1\nADD R6 R1");
            b.Emit("JMP select_global\narchive_next: LDR R0 207\nCONST R1 1\nADD R0 R1\nSTR 207 R0\nJMP archive_scan");
        }
        b.Emit("archive_insert:");
        if (fitnessDiversity)
        {
            b.Emit("LDR R0 205\nCONST R1 2\nSUB R0 R1\nJZ R0 fitness_full\nJMP fitness_ready\nfitness_full:\nLDR R0 143\nLDR R1 159\nGT R2 R0 R1\nJZ R2 fitness_first\nCONST R0 1\nSTR 206 R0\nLDR R0 159\nJMP fitness_admit\nfitness_first: CONST R0 0\nSTR 206 R0\nLDR R0 143\nfitness_admit: LDR R1 220\nGT R2 R1 R0\nJZ R2 select_global\nfitness_ready:");
        }
        b.Emit("LDR R0 206"); Address(b);
        foreach(var source in new[]{213,214,215,173,174,175,176,177,178,179,180,220,216,217,181,182})
            b.Emit($"LDR R0 {source}\nSTI R6 R0\nCONST R1 1\nADD R6 R1");
        b.ModAdd(206,1,2);
        b.Emit("LDR R0 205\nCONST R1 2\nGT R2 R1 R0\nJZ R2 select_global\nCONST R1 1\nADD R0 R1\nSTR 205 R0");
    }
    public static void CompareStructure(Experiment006DVmEmitter b)
    {
        b.Emit("encode: CONST R0 1\nSTR 191 R0\nCONST R0 0\nSTR 208 R0\nstructure_scan: LDR R0 208\nLDR R1 205\nSUB R1 R0\nJZ R1 encode_bytes");
        Address(b); b.Emit("CONST R4 0");
        for (var i = 0; i < 3; i++)
            b.Emit($"LDI R0 R6\nLDR R1 {213 + i}\nSUB R0 R1\nJZ R0 structure_equal_{i}\nCONST R1 1\nADD R4 R1\nstructure_equal_{i}: CONST R1 1\nADD R6 R1");
        b.Emit("LDR R0 208\nLDR R1 189\nSUB R0 R1\nJZ R0 save_distance\nJMP check_identity\nsave_distance: STR 190 R4\ncheck_identity: JZ R4 structure_seen\nJMP structure_next\nstructure_seen: CONST R0 0\nSTR 191 R0\nstructure_next: LDR R0 208\nCONST R1 1\nADD R0 R1\nSTR 208 R0\nJMP structure_scan");
    }
    private static void Address(Experiment006DVmEmitter b)
        => b.Emit("ADD R0 R0\nADD R0 R0\nADD R0 R0\nADD R0 R0\nCONST R1 132\nADD R0 R1\nMOV R6 R0");
    private static void ModVariable(Experiment006DVmEmitter b)
    { var label=b.Label("mod"); b.Emit($"{label}: GT R3 R2 R0\nJZ R3 {label}_sub\nJMP {label}_end\n{label}_sub: SUB R0 R2\nJMP {label}\n{label}_end:"); }
    private static void Random(Experiment006DVmEmitter b, int slot) => b.Emit($"LDR R0 {164 + slot}");
}

