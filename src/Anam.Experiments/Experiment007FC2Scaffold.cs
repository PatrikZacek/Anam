using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Task-independent joint generation and bounded experience, entirely executed in the VM.</summary>
public static class Experiment007FC2Scaffold
{
    /// <summary>Compiles a policy without any target labels, private witnesses or runtime host callbacks.</summary>
    public static byte[] Compile(Experiment007EPolicy policy, int seed, string condition = "full", bool publicationEnabled = true, bool generationOnly = false, bool originalGenerator = false, bool endpointRetention = true)
    {
        if (!Enum.IsDefined(policy) || seed is < 0 or > 65535) throw new ArgumentOutOfRangeException(nameof(seed));
        var b = new Experiment006DVmEmitter();
        var frame = Experiment006SynthesisScaffold.Frame();
        void Literal(int address, int value) => b.Emit($"CONST R6 {address}\nCONST R0 {value}\nSTI R6 R0");
        b.Emit("READ R0\nSTR 249 R0\nLDR R0 253\nJZ R0 c1_start\nJMP c1_retain\nc1_start: LDR R0 132\nJZ R0 initialize\nJMP search\ninitialize:");
        for (var i = 0; i < frame.Length; i++) if (frame[i] != 0) Literal(i, frame[i]);
        b.Set(132, 1);
        for (var i = 0; i < 6; i++) b.Set(138+i, (seed + i*37)%149);
        b.Emit("search: LDR R0 134\nJZ R0 generate\nHALT\ngenerate:");
        b.Increment16(135,136);
        if (policy == Experiment007EPolicy.Systematic)
        {
            // Task-independent affine traversal with a carry: unique bounded prefix, not full-space enumeration.
            for (var i=0;i<6;i++) b.ModAdd(138+i,1+i*19);
            b.ModAdd(133,1);
            b.Emit("LDR R0 133\nJZ R0 carry\nJMP generated\ncarry:");
            b.ModAdd(139,1); b.Emit("JMP generated");
        }
        else
        {
            if (originalGenerator) Experiment007ERandomEmitter.Emit(b,seed); else Experiment007FARandomEmitter.Emit(b,seed,lazy:condition!="no-recombination");
            b.Set(153,0);b.Set(154,0);
            b.Emit("LDR R0 166");b.DivideR0(4);b.Emit("STR 152 R0\nJZ R0 restart\nLDR R0 156\nJZ R0 restart");
            b.Emit("LDR R0 167");b.DivideR0(2);b.Emit("STR 153 R0\nLDR R1 156\nCONST R2 2\nSUB R1 R2\nJZ R1 parent_ready");b.Set(153,0);
            b.Emit("parent_ready: LDR R0 153\nJZ R0 parent_first\nCONST R6 188\nJMP parent_copy\nparent_first: CONST R6 171\nparent_copy:");
            for(var i=0;i<6;i++)b.Emit($"LDI R0 R6\nSTR {138+i} R0\nCONST R1 1\nADD R6 R1");
            b.Emit("LDR R0 168");b.DivideR0(6);b.Emit("STR 155 R0\nCONST R1 138\nADD R0 R1\nSTR 157 R0\nLDR R0 152\nCONST R1 3\nSUB R0 R1\nJZ R0 recombine\nLDR R0 152\nCONST R1 2\nSUB R0 R1\nJZ R0 reorder\nsubstitute: LDR R0 169\nLDR R6 157\nSTI R6 R0\nJMP generated\nreorder: LDR R6 157\nLDI R4 R6\nLDR R0 155");
            b.DivideR0(3);b.Emit("CONST R2 3\nMOV R0 R1\nJZ R0 reorder_first\nCONST R6 141\nJMP reorder_swap\nreorder_first: CONST R6 138\nreorder_swap: LDI R0 R6\nSTI R6 R4\nLDR R6 157\nSTI R6 R0\nJMP generated\nrecombine:");
            if(condition=="no-recombination") { b.Set(152,1); b.Emit("JMP substitute"); }
            else
            {
                b.Emit("LDR R0 170");b.DivideR0(2);b.Emit("STR 154 R0\nLDR R1 156\nCONST R2 2\nSUB R1 R2\nJZ R1 donor_ready");b.Set(154,0);
                b.Emit("donor_ready: LDR R0 154\nJZ R0 donor_first\nCONST R6 188\nJMP donor_copy\ndonor_first: CONST R6 171\ndonor_copy:"); Experiment007FC1Operators.EmitWholeEndpoint(b);
            }
            b.Emit("restart:");b.Set(152,0);b.Copy(160,138,6);
        }
        if (generationOnly) { b.Emit("generated: HALT\nc1_retain: HALT"); return new BytecodeAssembler().Assemble(b.ToString(),4096); }
        b.Emit("generated: CONST R0 138\nSTR 146 R0");
        Experiment007EDecoder.EmitDecoder(b,frame.Length);
        b.Emit($"CONST R0 {frame.Length}\nSTAGE R0");
        Literal(160,2);Literal(161,0);
        b.Emit("LDR R0 146\nCONST R1 138\nSUB R0 R1\nJZ R0 target_first\nCONST R0 4\nJMP target_ready\ntarget_first: CONST R0 1\ntarget_ready: CONST R6 162\nSTI R6 R0\nCONST R0 160\nCONST R1 3\nCBEGIN R0 R1 R2\nJZ R2 reject\nLDR R0 146\nCONST R1 138\nSUB R0 R1\nJZ R0 second_endpoint\nJMP prepare\nsecond_endpoint: CONST R0 141\nSTR 146 R0\nJMP encode\nprepare:");
        var descriptor = new byte[]{2,1,4,0,1,2,4,2,1,4,0};
        for(var i=0;i<descriptor.Length;i++)Literal(160+i,descriptor[i]);
        b.Emit("CONST R0 160\nCONST R1 11\nCBEGIN R0 R1 R2\nJZ R2 reject\nCTRIAL R2 R3\nSTR 145 R2\nSTR 144 R3\nJZ R2 reject\nCONST R0 1\nSTR 253 R0\nHALT\nc1_retain: CONST R0 0\nSTR 253 R0");
        b.Emit("LDR R0 249"); b.DivideR0(2); b.Emit("STR 250 R0\nMOV R0 R1"); b.DivideR0(2); b.Emit("STR 251 R0\nSTR 252 R1");
        if(policy!=Experiment007EPolicy.Systematic && condition!="no-memory") Experiment007FC2Retention.Emit(b,policy,condition,endpointRetention);
        b.Emit("accept: LDR R0 137\nLDR R3 144\nGT R1 R3 R0\nJZ R1 reject");
        if(publicationEnabled)b.Emit("CCOMMIT R1\nJZ R1 advance\nLDR R0 144\nSTR 137 R0\nJMP advance");
        else b.Emit("JMP reject");
        b.Emit("reject: CABORT\nadvance: LDR R0 137\nCONST R1 4\nSUB R0 R1\nJZ R0 finished\nLDR R0 136\nJZ R0 done\nfinished: CONST R0 1\nSTR 134 R0\ndone: HALT");
        return new BytecodeAssembler().Assemble(b.ToString(),4096);
    }
}






