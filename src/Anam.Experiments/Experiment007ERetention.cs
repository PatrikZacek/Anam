namespace Anam.Experiments;

/// <summary>Two bounded 17-byte entries; fragmented physical storage never overlaps response or candidate bytes.</summary>
internal static class Experiment007ERetention
{
    public static void Emit(Experiment006DVmEmitter b,Experiment007EPolicy policy,string condition)
    {
        // Store only complete ready executions; the eight values then form an exact signature.
        if(condition!="no-behavior")
            for(var i=0;i<8;i++) b.Emit($"LDR R0 {208+5*i}\nCONST R1 7\nSUB R0 R1\nJZ R0 ready_{i}\nJMP accept\nready_{i}:");
        b.Emit("LDR R0 156\nCONST R1 2\nSUB R0 R1\nJZ R0 archive_full\nLDR R0 156\nSTR 158 R0\nCONST R1 1\nADD R0 R1\nSTR 156 R0\nJMP insert\narchive_full:");
        if(policy==Experiment007EPolicy.Recency) { b.Emit("LDR R0 159\nSTR 158 R0");b.ModAdd(159,1,2); }
        else
        {
            b.Emit("LDR R0 185\nLDR R1 246\nGT R2 R0 R1\nJZ R2 evict_first\nCONST R0 1\nSTR 158 R0\nLDR R0 246\nJMP admission\nevict_first: CONST R0 0\nSTR 158 R0\nLDR R0 185\nadmission: LDR R1 144\nGT R2 R1 R0\nJZ R2 not_better\nJMP insert\nnot_better:");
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
        b.Emit("insert: LDR R0 158\nJZ R0 insert_first\nCONST R6 188\nJMP insert_ready\ninsert_first: CONST R6 171\ninsert_ready:");
        foreach(var source in Enumerable.Range(138,6).Concat(Enumerable.Range(0,8).Select(i=>207+5*i)).Concat(new[]{144,135,136}))
        {
            var label=b.Label("archive_next");
            b.Emit($"LDR R0 {source}\nSTI R6 R0\nCONST R1 1\nADD R6 R1\nCONST R1 200\nMOV R0 R6\nSUB R0 R1\nJZ R0 {label}_wrap\nJMP {label}\n{label}_wrap: CONST R6 244\n{label}:");
        }
    }
}
