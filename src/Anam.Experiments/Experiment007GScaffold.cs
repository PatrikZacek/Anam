using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Opt-in endpoint search policy. All construction, credit arithmetic and retention execute in the VM.</summary>
public static class Experiment007GScaffold
{
    /// <summary>Compiles J or P without accepting labels or reference solutions. Neutral fixture mode suppresses random proposals.</summary>
    public static byte[] Compile(string variant, int seed, bool fixture = false, bool publication = true)
    {
        if (variant is not ("J" or "P" or "O") || seed is < 0 or > 65535) throw new ArgumentException("007G policy");
        var b = new Experiment006DVmEmitter();
        var frame = Experiment006SynthesisScaffold.Frame();
        void Set(int a,int v)=>b.Set(a,v);
        void Copy(int a,int z,int n)=>b.Copy(a,z,n);
        b.Emit("READ R0\nLDR R0 132\nJZ R0 initialize\nJMP dispatch\ninitialize:");
        for(int i=0;i<frame.Length;i++)b.Emit($"CONST R6 {i}\nCONST R0 {frame[i]}\nSTI R6 R0");
        Set(132,1); Set(171,121); Set(181,121);
        b.Emit("dispatch: LDR R0 134\nJZ R0 active\nHALT\nactive: LDR R0 137\nJZ R0 generate\nCONST R1 1\nSUB R0 R1\nJZ R0 construct\nJMP retain\ngenerate:");
        // Query 256 is always reserved for a complete validation. P requires two remaining query slots.
        b.Emit($"LDR R0 193\nCONST R1 {(variant=="P"?254:255)}\nGT R2 R1 R0\nJZ R2 final_pair\nLDR R0 194\nJZ R0 new_candidate\nJMP finish\nnew_candidate:");
        b.Increment16(135,136);
        b.Emit("LDR R0 133\nSTR 153 R0\nCONST R1 3\nSUB R1 R0\nSTR 133 R1");
        if(variant!="J")
        {
            b.Emit("LDR R0 178\nCONST R1 4\nSUB R0 R1\nJZ R0 use_second\nLDR R0 188\nSUB R0 R1\nJZ R0 use_first\nJMP selected\nuse_second:");Set(153,3);b.Emit("JMP selected\nuse_first:");Set(153,0);
        }
        b.Emit("selected:");Copy(171,138,3);Copy(181,141,3);
        if(!fixture)
        {
            // Same domain-keyed generator, evaluated in a separate activation to leave trial headroom.
            Experiment007FARandomEmitter.Emit(b,seed);
            b.Emit("LDR R0 166");b.DivideR0(4);b.Emit("STR 152 R0\nJZ R0 restart\nLDR R0 153\nJZ R0 check_first\nLDR R0 192\nJMP check_slot\ncheck_first: LDR R0 191\ncheck_slot: JZ R0 restart\nLDR R0 168");b.DivideR0(3);
            b.Emit("STR 155 R0\nLDR R1 153\nADD R0 R1\nCONST R1 138\nADD R0 R1\nSTR 157 R0\nLDR R0 152\nCONST R1 3\nSUB R0 R1\nJZ R0 reorder\nLDR R0 169\nLDR R6 157\nSTI R6 R0\nJMP generated\nreorder: LDR R6 157\nLDI R4 R6\nLDR R0 153\nCONST R1 138\nADD R0 R1\nMOV R6 R0\nLDI R0 R6\nLDR R6 157\nSTI R6 R0\nLDR R6 153\nCONST R1 138\nADD R6 R1\nSTI R6 R4\nJMP generated\nrestart: LDR R6 153\nCONST R1 138\nADD R6 R1");
            for(int i=0;i<3;i++)b.Emit($"LDR R0 {160+i}\nSTI R6 R0\nCONST R1 1\nADD R6 R1");
        }
        b.Emit("generated:");Set(154,0);Set(158,0);Set(159,1);Set(244,0);Set(137,1);b.Emit("HALT\nfinal_pair:");
        Copy(171,138,3);Copy(181,141,3);Set(244,1);Set(137,1);b.Emit("HALT\nconstruct:");
        if(variant=="P")
        {
            b.Emit("LDR R0 244\nJZ R0 measurement\nJMP build\nmeasurement: LDR R0 153\nJZ R0 partner_second\nCONST R6 138\nJMP partner\npartner_second: CONST R6 141\npartner: LDR R0 154\nCONST R1 121\nADD R0 R1\nSTI R6 R0\nCONST R1 1\nADD R6 R1\nCONST R0 0\nSTI R6 R0\nADD R6 R1\nSTI R6 R0");
        }
        b.Emit("build:");b.Increment16(193,194);Set(146,138);
        Experiment007EDecoder.EmitDecoder(b,frame.Length);
        b.Emit($"CONST R0 {frame.Length}\nSTAGE R0");
        Set(160,2);Set(161,0);
        b.Emit("LDR R0 146\nCONST R1 138\nSUB R0 R1\nJZ R0 stage_first\nCONST R0 4\nJMP stage_target\nstage_first: CONST R0 1\nstage_target: STR 162 R0\nCONST R0 160\nCONST R1 3\nCBEGIN R0 R1 R2\nJZ R2 invalid\nLDR R0 146\nCONST R1 138\nSUB R0 R1\nJZ R0 build_second\nJMP trial\nbuild_second:");Set(146,141);b.Emit("JMP encode\ntrial:");
        var desc=new byte[]{2,1,4,0,1,2,4,2,1,4,0};
        for(int i=0;i<desc.Length;i++)Set(160+i,desc[i]);
        b.Emit("CONST R0 160\nCONST R1 11\nCBEGIN R0 R1 R2\nJZ R2 invalid\nCTRIAL R2 R3\nSTR 144 R3\nJZ R2 invalid");
        // Reject an incomplete response separately from an exact zero score.
        foreach(var (a,v) in new[]{(200,2),(201,4),(202,2)})b.Emit($"LDR R0 {a}\nCONST R1 {v}\nSUB R0 R1\nJZ R0 check_{a}\nJMP invalid\ncheck_{a}:");
        for(int i=0;i<8;i++)b.Emit($"LDR R0 {208+5*i}\nCONST R1 7\nSUB R0 R1\nJZ R0 ready_{i}\nJMP invalid\nready_{i}:");
        Set(145,1);Set(137,2);b.Emit("HALT\ninvalid:");Set(145,0);Set(159,0);Set(137,2);b.Emit("CABORT\nHALT\nretain: LDR R0 244\nJZ R0 candidate_credit\nJMP validate\ncandidate_credit:");
        if(variant=="P")
        {
            b.Emit("LDR R0 154\nJZ R0 first_probe\nLDR R0 159\nJZ R0 next\nLDR R0 145\nJZ R0 next\nLDR R0 158\nLDR R1 144\nADD R0 R1\nSTR 158 R0\nCONST R1 5\nGT R2 R1 R0\nJZ R2 contract_failure\nJMP archive\nfirst_probe:");Copy(144,158,1);Set(154,1);Set(137,1);b.Emit("CABORT\nHALT");
        }
        else if(variant=="O")
        {
            b.Emit("LDR R0 145\nJZ R0 next");Copy(144,158,1);b.Emit("JMP archive");
        }
        else
        {
            b.Emit("LDR R0 145\nJZ R0 next\nLDR R0 156\nJZ R0 joint_accept\nLDR R0 144\nLDR R1 246\nGT R2 R0 R1\nJZ R2 next\njoint_accept:");Copy(144,246,1);Set(156,1);Copy(144,158,1);
        }
        b.Emit("archive: LDR R0 153\nJZ R0 archive_first\nCONST R6 181\nLDR R0 192\nLDR R1 188\nJMP archive_compare\narchive_first: CONST R6 171\nLDR R0 191\nLDR R1 178\narchive_compare:");
        if(variant!="J")b.Emit("JZ R0 archive_write\nLDR R0 158\nGT R2 R0 R1\nJZ R2 next");
        b.Emit("archive_write: LDR R5 153\nCONST R1 138\nADD R5 R1");
        for(int i=0;i<3;i++)b.Emit("LDI R0 R5\nSTI R6 R0\nCONST R1 1\nADD R5 R1\nADD R6 R1");
        // Archive behavior values come only from the actual observation buffer.
        b.Emit("LDR R0 153\nJZ R0 behavior_first\nCONST R5 212\nJMP behavior_copy\nbehavior_first: CONST R5 207\nbehavior_copy:");
        for(int i=0;i<4;i++)b.Emit("LDI R0 R5\nSTI R6 R0\nCONST R1 1\nADD R6 R1\nCONST R1 10\nADD R5 R1");
        foreach(int a in new[]{158,135,136})b.Emit($"LDR R0 {a}\nSTI R6 R0\nCONST R1 1\nADD R6 R1");
        b.Emit("LDR R0 153\nJZ R0 occupy_first");Set(192,1);b.Emit("JMP next\noccupy_first:");Set(191,1);
        b.Emit("next: CABORT");Set(137,0);
        if(variant!="J")b.Emit("LDR R0 178\nCONST R1 4\nSUB R0 R1\nJZ R0 first_perfect\nHALT\nfirst_perfect: LDR R0 188\nSUB R0 R1\nJZ R0 final_pair\nHALT");
        else b.Emit("LDR R0 246\nCONST R1 4\nSUB R0 R1\nJZ R0 final_pair\nHALT");
        b.Emit("validate: LDR R0 145\nJZ R0 finish\nLDR R0 144\nCONST R1 4\nSUB R0 R1\nJZ R0 publish\nJMP finish\npublish:");
        if(publication)b.Emit("CCOMMIT R0\nSTR 199 R0");
        b.Emit("finish: CABORT");Set(134,1);b.Emit("HALT\ncontract_failure:");Set(199,2);b.Emit("JMP finish");
        return new BytecodeAssembler().Assemble(b.ToString(),4096);
    }
}

