using Anam.Engine;

namespace Anam.Experiments;

/// <summary>Neutral, development-authored archive fixture. It is not an autonomous synthesis task.</summary>
public static class Experiment007FC1MechanismFixture
{
    /// <summary>Compiles the actual retention and recombination operators around three explicit neutral records.</summary>
    public static byte[] Compile(Experiment007EPolicy policy = Experiment007EPolicy.Recency, bool representedComponents = false)
    {
        var b = new Experiment006DVmEmitter();
        var frame = Experiment006SynthesisScaffold.Frame();
        // A and B differ only in generic MOV cells. No Boolean target or private witness is used.
        int[] a = [1, 0, 0, 1, 0, 0]; int[] donor = [2, 0, 0, 2, 0, 0]; int[] candidate = [3, 0, 0, 3, 0, 0];
        if (representedComponents) candidate = [1, 0, 0, 2, 0, 0];
        for (var i = 0; i < frame.Length; i++) b.Set(i, frame[i]);
        for (var i = 0; i < 6; i++) { b.Set(171 + i, a[i]); b.Set(188 + i, donor[i]); b.Set(138 + i, candidate[i]); }
        b.Set(156, 2); b.Set(186, 1); b.Set(247, 2); b.Set(135, 3); b.Set(185,2); b.Set(246,2);
        for (var i = 0; i < 8; i++) { b.Set(208 + 5 * i, 7); b.Set(207 + 5 * i, 9); }
        b.Emit("READ R0"); b.DivideR0(2); b.Emit("STR 250 R0\nMOV R0 R1"); b.DivideR0(2); b.Emit("STR 251 R0\nSTR 252 R1");
        Experiment007FC1Retention.Emit(b, policy, "full");
        b.Emit("accept:"); b.Copy(171, 138, 6); b.Set(155, 3); b.Emit("CONST R6 188");
        Experiment007FC1Operators.EmitWholeEndpoint(b);
        b.Emit("generated: CONST R0 138\nSTR 146 R0"); Experiment007EDecoder.EmitDecoder(b, frame.Length);
        b.Emit($"CONST R0 {frame.Length}\nSTAGE R0");
        b.Set(160, 2); b.Set(161, 0);
        b.Emit("LDR R0 146\nCONST R1 138\nSUB R0 R1\nJZ R0 fixture_first\nCONST R0 4\nJMP fixture_target\nfixture_first: CONST R0 1\nfixture_target: STR 162 R0\nCONST R0 160\nCONST R1 3\nCBEGIN R0 R1 R2\nJZ R2 fixture_end\nLDR R0 146\nCONST R1 138\nSUB R0 R1\nJZ R0 fixture_second\nJMP fixture_prepare\nfixture_second: CONST R0 141\nSTR 146 R0\nJMP encode\nfixture_prepare:");
        byte[] descriptor = [2, 1, 4, 0, 1, 2, 4, 2, 1, 4, 0];
        for (var i = 0; i < descriptor.Length; i++) b.Set(160 + i, descriptor[i]);
        b.Emit("CONST R0 160\nCONST R1 11\nCBEGIN R0 R1 R2\nCTRIAL R2 R3\nCCOMMIT R1\nCABORT\nfixture_end: HALT");
        return new BytecodeAssembler().Assemble(b.ToString(), 4096);
    }
}
