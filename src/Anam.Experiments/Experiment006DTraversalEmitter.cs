namespace Anam.Experiments;
/// <summary>Compiles a bijective base-149 traversal into VM instructions; no runtime host candidate generator.</summary>
internal static class Experiment006DTraversalEmitter
{
    public static void Emit(Experiment006DVmEmitter b)
    {
        b.Increment16(238, 239);
        b.Copy(210, 213, 3);
        b.ModAdd(210, 1); b.ModAdd(211, 37); b.ModAdd(212, 73);
        // Carries of the unmixed base-149 counter add the corresponding triangular terms.
        b.ModAdd(242, 1);
        b.Emit("LDR R0 242\nJZ R0 carry_digit1\nJMP encode\ncarry_digit1:");
        b.ModAdd(211, 1); b.ModAdd(212, 19); b.ModAdd(243, 1);
        b.Emit("LDR R0 243\nJZ R0 carry_digit2\nJMP encode\ncarry_digit2:");
        b.ModAdd(212, 1); b.ModAdd(244, 1);
        b.Emit("JMP encode");
    }
}
