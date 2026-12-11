using Anam.Engine;
namespace Anam.Experiments;

/// <summary>007FA-rotadd6-v1: domain-keyed six-round byte Feistel permutation, entirely VM executed.</summary>
public static class Experiment007FARandomEmitter
{
    internal static void Emit(Experiment006DVmEmitter b, int seed, bool lazy=false)
    {
        // Scratch 145..151 is dead before decoding; output domains retain historical addresses 160..170.
        int start=lazy?6:0;
        b.Set(147, (37*start)&255); b.Set(148, (73*start)&255); b.Set(149, (seed+29*start)&255); b.Set(150, 160+start);
        b.Emit($"fa_domain: LDR R4 135\nCONST R1 {seed&255}\nADD R4 R1\nLDR R1 147\nADD R4 R1\nLDR R5 136\nCONST R1 {seed>>8}\nADD R5 R1\nLDR R1 148\nADD R5 R1\nLDR R0 149\nSTR 151 R0");
        b.Emit("LDR R7 151\nCONST R3 6");
        b.Emit("fa_round: MOV R0 R5\nADD R0 R0\nADD R0 R0\nADD R0 R0\nADD R0 R0\nADD R0 R5\nADD R0 R7\nCONST R6 0");
        // Constant-time nibble split; no unbounded division or multiplication loops.
        for(int bit=7;bit>=4;bit--)
        {
            var label=b.Label("fa_nibble");
            b.Emit($"CONST R1 {1<<bit}\nGT R2 R1 R0\nJZ R2 {label}_take\nJMP {label}_end\n{label}_take: SUB R0 R1\nCONST R1 {1<<(bit-4)}\nADD R6 R1\n{label}_end:");
        }
        b.Emit("ADD R0 R0\nADD R0 R0\nADD R0 R0\nADD R0 R0\nADD R0 R6\nADD R0 R4\nMOV R4 R5\nMOV R5 R0\nCONST R1 29\nADD R7 R1\nCONST R1 1\nSUB R3 R1\nJZ R3 fa_output\nJMP fa_round\nfa_output: MOV R0 R5");
        b.DivideR0(149);
        b.Emit("LDR R6 150\nSTI R6 R0");
        if(lazy) {
            b.Emit("MOV R0 R6\nCONST R1 166\nSUB R0 R1\nJZ R0 fa_choose\nMOV R0 R6\nCONST R1 165\nSUB R0 R1\nJZ R0 fa_ready\nMOV R0 R6\nCONST R1 169\nGT R2 R1 R0\nJZ R2 fa_ready\nMOV R0 R6\nCONST R1 168\nSUB R0 R1\nJZ R0 fa_after_position\nJMP fa_next\nfa_choose: LDR R0 166");
            b.DivideR0(4);b.Emit("STR 146 R0\nJZ R0 fa_restart\nLDR R0 156\nJZ R0 fa_restart\nJMP fa_next\nfa_restart:");
            b.Set(147,0);b.Set(148,0);b.Set(149,seed&255);b.Set(150,160);b.Emit("JMP fa_domain\nfa_after_position: LDR R0 146\nCONST R1 2\nSUB R0 R1\nJZ R0 fa_ready\nLDR R0 146\nCONST R1 3\nSUB R0 R1\nJZ R0 fa_skip_replacement\nJMP fa_next\nfa_skip_replacement:");
            foreach(var (address,increment) in new[]{(147,37),(148,73),(149,29)})b.Emit($"LDR R0 {address}\nCONST R1 {increment}\nADD R0 R1\nSTR {address} R0");
            b.Emit("CONST R1 1\nADD R6 R1\nfa_next:");
        }
        b.Emit("CONST R1 1\nADD R6 R1\nSTR 150 R6\nCONST R1 171\nSUB R6 R1\nJZ R6 fa_ready");
        foreach(var (address,increment) in new[]{(147,37),(148,73),(149,29)})
            b.Emit($"LDR R0 {address}\nCONST R1 {increment}\nADD R0 R1\nSTR {address} R0");
        b.Emit("JMP fa_domain\nfa_ready:");
    }

    internal static void PowerOfTwoRemainder(Experiment006DVmEmitter b,int modulus)
    {
        for(int value=128;value>=modulus;value/=2) {
            var label=b.Label("fa_mod");
            b.Emit($"CONST R1 {value}\nGT R2 R1 R0\nJZ R2 {label}_take\nJMP {label}_end\n{label}_take: SUB R0 R1\n{label}_end:");
        }
    }

    /// <summary>Target-free census entry point; counter RAM 135/136 is supplied only by the diagnostic harness.</summary>
    public static byte[] CompileDraws(int seed, bool original=false, bool internalWord=false)
    {
        var b=new Experiment006DVmEmitter();
        if(!original) Emit(b,seed);
        else if(!internalWord) Experiment007ERandomEmitter.Emit(b,seed);
        else
        {
            b.Emit("LDR R4 135\nLDR R5 136\nCONST R6 160\nword_slot: MOV R0 R4\nADD R0 R5");
            b.DivideR0(149);
            b.Emit("STI R6 R0\nCONST R1 1\nADD R6 R1\nCONST R1 171\nMOV R0 R6\nSUB R0 R1\nJZ R0 word_ready\nMOV R0 R4\nCONST R1 75\nADD R4 R1\nGT R2 R0 R4\nCONST R1 127\nADD R5 R1\nADD R5 R2\nJMP word_slot\nword_ready:");
        }
        b.Emit("HALT"); return new BytecodeAssembler().Assemble(b.ToString(),4096);
    }

    /// <summary>Existing retention code in isolation; harness provides neutral ready signatures, never labels.</summary>
    public static byte[] CompileRetention(Experiment007EPolicy policy)
    {
        var b=new Experiment006DVmEmitter(); Experiment007ERetention.Emit(b,policy,"full");
        b.Emit("accept: HALT");return new BytecodeAssembler().Assemble(b.ToString(),4096);
    }

    /// <summary>Label-free decoder diagnostic; tokens and endpoint pointer are diagnostic inputs.</summary>
    public static byte[] CompileDecoder()
    {
        var b=new Experiment006DVmEmitter();var frame=Experiment006SynthesisScaffold.Frame();
        for(int i=0;i<frame.Length;i++)b.Set(i,frame[i]);
        Experiment007EDecoder.EmitDecoder(b,frame.Length);b.Emit("HALT");
        return new BytecodeAssembler().Assemble(b.ToString(),4096);
    }
}
