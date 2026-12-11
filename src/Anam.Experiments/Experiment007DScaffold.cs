using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Version-1 target-independent finite joint policy compiler. Candidate bytes and acceptance decisions are produced only by executed VM instructions.</summary>
public static class Experiment007DScaffold
{
    /// <summary>Version of the restricted arithmetic-predicate policy; not the unrestricted 006D grammar.</summary>
    public const int Version = 1;
    /// <summary>Initialized flag, followed by cursor, done, attempt low/high, best score and two current genomes.</summary>
    public const int StateAddress = 132;

    /// <summary>Compiles a cyclic traversal of 16 by 16 programs. No labels, function IDs, witness bytes or target-specific seed are accepted.</summary>
    public static byte[] Compile(byte start = 0, bool publicationEnabled = true)
    {
        var b = new Experiment006DVmEmitter();
        var frame = Experiment006SynthesisScaffold.Frame();
        if (frame.Length != StateAddress) throw new InvalidOperationException("Neutral frame layout changed.");
        void Literal(int address, int value) => b.Emit($"CONST R6 {address}\nCONST R0 {value}\nSTI R6 R0");
        void Descriptor(byte[] descriptor)
        {
            for (var i=0;i<descriptor.Length;i++) Literal(160+i,descriptor[i]);
            b.Emit($"CONST R0 160\nCONST R1 {descriptor.Length}\nCBEGIN R0 R1 R2");
        }
        b.Emit("LDR R0 132\nJZ R0 initialize\nJMP search\ninitialize:");
        // Public neutral framing only: all computation cells remain NOP until runtime decoding.
        for(var i=0;i<frame.Length;i++) if(frame[i]!=0) Literal(i,frame[i]);
        b.Set(133,start);b.Set(132,1);
        b.Emit("search: LDR R0 134\nJZ R0 generate\nHALT\ngenerate:");
        b.Increment16(135,136);
        b.Emit("LDR R0 133");b.DivideR0(16);
        b.Emit("STR 138 R0\nSTR 139 R1\nCONST R0 0\nSTR 140 R0\ndecode:\nLDR R0 140\nCONST R1 138\nADD R0 R1\nLDI R0 R0");
        b.DivideR0(4);b.Emit("STR 148 R1\nSTR 149 R0");
        var cell = Experiment006SynthesisScaffold.CellStart;
        // Generic arithmetic family: NOP, MOV, ADD, SUB. Operand roles come from the neutral two-input ABI.
        for(var i=0;i<12;i++) Literal(cell+i,0);
        b.Emit("LDR R0 148\nJZ R0 arithmetic_done\nCONST R1 1\nSUB R0 R1\nJZ R0 arithmetic_move\nSUB R0 R1\nJZ R0 arithmetic_add\nJMP arithmetic_sub\narithmetic_move:");
        Literal(cell,(byte)OpCode.Move);b.Emit("JMP arithmetic_operands\narithmetic_add:");
        Literal(cell,(byte)OpCode.Add);b.Emit("JMP arithmetic_operands\narithmetic_sub:");
        Literal(cell,(byte)OpCode.Subtract);b.Emit("arithmetic_operands:");Literal(cell+1,0);Literal(cell+2,1);
        b.Emit("arithmetic_done:");Literal(cell+4,(byte)OpCode.GreaterThan);Literal(cell+5,2);
        b.Emit("LDR R0 149\nJZ R0 compare_zero\nCONST R1 1\nSUB R0 R1\nJZ R0 compare_one\nSUB R0 R1\nJZ R0 zero_compare\nJMP one_compare\ncompare_zero:");
        Literal(cell+6,0);Literal(cell+7,2);b.Emit("JMP decoded\ncompare_one:");
        Literal(cell+6,0);Literal(cell+7,3);b.Emit("JMP decoded\nzero_compare:");
        Literal(cell+6,2);Literal(cell+7,0);b.Emit("JMP decoded\none_compare:");
        Literal(cell+6,3);Literal(cell+7,0);
        b.Emit($"decoded: CONST R0 {frame.Length}\nSTAGE R0");
        Literal(160,2);Literal(161,0);
        b.Emit("LDR R0 140\nJZ R0 first_target\nCONST R0 4\nJMP target_ready\nfirst_target: CONST R0 1\ntarget_ready: CONST R6 162\nSTI R6 R0\nCONST R0 160\nCONST R1 3\nCBEGIN R0 R1 R2\nSTR 150 R2\nJZ R2 reject\nLDR R0 140\nJZ R0 next_endpoint\nJMP prepare\nnext_endpoint: CONST R0 1\nSTR 140 R0\nJMP decode\nprepare:");
        // Host-authored fixed topology is already installed; each proposal replaces both program targets, not links.
        Descriptor([2,1,4,0,1,2,4,2,1,4,0]);
        b.Emit("STR 145 R2\nJZ R2 reject\nCTRIAL R2 R3\nSTR 144 R2\nSTR 143 R3\nJZ R2 reject\nLDR R0 137\nGT R1 R3 R0\nJZ R1 reject");
        if(publicationEnabled)
        {
            b.Emit("CCOMMIT R1\nSTR 146 R1\nJZ R1 advance\nLDR R0 143\nSTR 137 R0\nLDR R0 138\nSTR 141 R0\nLDR R0 139\nSTR 142 R0\nJMP advance");
        }
        else b.Emit("JMP reject");
        b.Emit("reject: CABORT\nadvance: LDR R0 133\nCONST R1 1\nADD R0 R1\nSTR 133 R0\nLDR R0 137\nCONST R1 4\nSUB R0 R1\nJZ R0 finished\nLDR R0 136\nJZ R0 done\nfinished: CONST R0 1\nSTR 134 R0\ndone: HALT");
        return new BytecodeAssembler().Assemble(b.ToString(),4096);
    }
}
