using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Canonical research vocabulary; encoding helper is used by analysis/baselines, never to generate learner candidates.</summary>
public static class Experiment006DGrammar
{
    /// <summary>Number of byte-distinct cells in the unchanged original vocabulary.</summary>
    public const int Count = 149;
    /// <summary>Encodes one canonical token. VM learners independently implement this mapping as instructions.</summary>
    public static byte[] Encode(int token)
    {
        if (token is < 0 or >= Count) throw new ArgumentOutOfRangeException(nameof(token));
        if (token == 0) return [0, 0, 0, 0];
        if (token < 49)
        {
            var family = (token - 1) / 16; var operand = (token - 1) % 16;
            return [(byte)(family switch { 0 => OpCode.Move, 1 => OpCode.Add, _ => OpCode.Subtract }), (byte)(operand / 4), (byte)(operand % 4), 0];
        }
        if (token < 113) { var n = token - 49; return [(byte)OpCode.GreaterThan, (byte)(n / 16), (byte)(n / 4 % 4), (byte)(n % 4)]; }
        if (token < 129) { var n = token - 113; return [(byte)OpCode.LoadImmediate, (byte)(n / 4), (byte)(n % 4), 0]; }
        if (token < 145) { var n = token - 129; return [(byte)OpCode.JumpIfZero, (byte)(n / 4), (byte)(Experiment006SynthesisScaffold.CellStart + 4 * (n % 4)), 0]; }
        return [(byte)OpCode.Jump, (byte)(Experiment006SynthesisScaffold.CellStart + 4 * (token - 145)), 0, 0];
    }
    /// <summary>Assembles a research-only genome into the neutral frame.</summary>
    public static byte[] Program(params int[] tokens)
    {
        if (tokens.Length != 3) throw new ArgumentException("Exactly three cells required.");
        var code = Experiment006SynthesisScaffold.Frame();
        for (var i = 0; i < 3; i++) Encode(tokens[i]).CopyTo(code, Experiment006SynthesisScaffold.CellStart + 4 * i);
        return code;
    }
}
