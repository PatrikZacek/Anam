namespace Anam.Experiments;

/// <summary>Shared VM emission for whole-endpoint copying; the host never constructs child bytes.</summary>
internal static class Experiment007FC1Operators
{
    public static void EmitWholeEndpoint(Experiment006DVmEmitter b)
    {
        b.Emit("LDR R0 155"); b.DivideR0(3);
        b.Emit("MOV R0 R1\nJZ R0 c1_endpoint_zero\nCONST R0 3\nc1_endpoint_zero: ADD R6 R0\nCONST R5 138\nADD R5 R0\nCONST R4 3\nc1_copy_endpoint: LDI R0 R6\nSTI R5 R0\nCONST R1 1\nADD R6 R1\nADD R5 R1\nSUB R4 R1\nJZ R4 generated\nJMP c1_copy_endpoint");
    }
}
