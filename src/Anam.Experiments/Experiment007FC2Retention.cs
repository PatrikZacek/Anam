namespace Anam.Experiments;

/// <summary>Two bounded 17-byte entries; fragmented physical storage never overlaps response or candidate bytes.</summary>
internal static class Experiment007FC2Retention
{
    public static void Emit(Experiment006DVmEmitter b,Experiment007EPolicy policy,string condition, bool endpointRetention)
    {
        // Store only complete ready executions; the eight values then form an exact signature.
        if(condition!="no-behavior")
            for(var i=0;i<8;i++) b.Emit($"LDR R0 {208+5*i}\nCONST R1 7\nSUB R0 R1\nJZ R0 ready_{i}\nJMP accept\nready_{i}:");
        b.Emit("LDR R0 156\nCONST R1 2\nSUB R0 R1\nJZ R0 archive_full\nLDR R0 156\nSTR 158 R0\nCONST R1 1\nADD R0 R1\nSTR 156 R0\nJMP insert\narchive_full:");
        // Shared B/C/D endpoint-aware admission: a full archive need not evict either
        // record for a pair whose two endpoint fragments are already represented.
        // Explicit current-candidate advice may override this neutral admission filter.
        if (endpointRetention)
        {
        b.Emit("LDR R0 252\nJZ R0 c1_fragment_check\nJMP c1_fragment_novel\nc1_fragment_check:");
        for (var endpoint=0; endpoint<2; endpoint++)
        {
            for (var slot=0; slot<2; slot++)
            {
                for (var token=0; token<3; token++)
                    b.Emit($"LDR R0 {138+endpoint*3+token}\nLDR R1 {(slot==0?171:188)+endpoint*3+token}\nSUB R0 R1\nJZ R0 c1_equal_{endpoint}_{slot}_{token}\nJMP c1_different_{endpoint}_{slot}\nc1_equal_{endpoint}_{slot}_{token}:");
                b.Emit($"JMP c1_next_endpoint_{endpoint}\nc1_different_{endpoint}_{slot}:");
            }
            b.Emit($"JMP c1_fragment_novel\nc1_next_endpoint_{endpoint}:");
        }
        b.Emit("JMP accept\nc1_fragment_novel:");
        }
        if(policy==Experiment007EPolicy.Recency) { b.Emit("LDR R0 159\nSTR 158 R0");b.ModAdd(159,1,2); }
        else
        {
            b.Emit("LDR R0 185\nLDR R1 246\nGT R2 R0 R1\nJZ R2 evict_first\nCONST R0 1\nSTR 158 R0\nLDR R0 246\nJMP admission\nevict_first: CONST R0 0\nSTR 158 R0\nLDR R0 185\nadmission: LDR R2 252\nJZ R2 c1_admission\nJMP insert\nc1_admission: LDR R1 144\nGT R2 R1 R0\nJZ R2 not_better\nJMP insert\nnot_better:");
            if(policy==Experiment007EPolicy.Behavior && condition!="no-behavior")
            {
                b.Emit("SUB R1 R0\nJZ R1 novelty\nJMP accept\nnovelty:");
                for(var slot=0;slot<2;slot++)
                {
                    for(var i=0;i<8;i++)
                    {
                        var address=(slot==0?177:194)+i;if(address>=200)address+=44;
                        b.Emit($"LDR R0 {207+5*i}\nLDR R1 {address}\nSUB R0 R1\nJZ R0 same_{slot}_{i}\nJMP distinct_{slot}\nsame_{slot}_{i}:");
                    }
                    b.Emit($"JMP accept\ndistinct_{slot}:");
                }
            }
            else b.Emit("JMP accept");
        }
        b.Emit("insert: LDR R0 156\nCONST R1 2\nSUB R0 R1\nJZ R0 c1_protection\nJMP c1_insert\nc1_protection: LDR R0 158\nCONST R1 250\nADD R0 R1\nLDI R0 R0\nJZ R0 c1_insert\nLDR R0 158\nCONST R1 1\nSUB R1 R0\nSTR 158 R1\nCONST R0 250\nADD R0 R1\nLDI R0 R0\nJZ R0 c1_insert\nJMP accept\nc1_insert: LDR R0 158\nJZ R0 insert_first\nCONST R6 188\nJMP insert_ready\ninsert_first: CONST R6 171\ninsert_ready:");
        // Compact VM loops preserve the physical layout; no new genome storage is allocated.
        foreach (var block in new[] { (Source:138, Count:6, Stride:1), (Source:207, Count:8, Stride:5), (Source:144, Count:1, Stride:1), (Source:135, Count:2, Stride:1) })
        {
            var label = b.Label("c1_archive_loop");
            b.Emit($"CONST R4 {block.Source}\nCONST R5 {block.Count}\n{label}: LDI R0 R4\nSTI R6 R0\nCONST R1 {block.Stride}\nADD R4 R1\nCONST R1 1\nADD R6 R1\nSUB R5 R1\nCONST R1 200\nMOV R0 R6\nSUB R0 R1\nJZ R0 {label}_wrap\nJMP {label}_next\n{label}_wrap: CONST R6 244\n{label}_next: JZ R5 {label}_done\nJMP {label}\n{label}_done:");
        }
    }
}
