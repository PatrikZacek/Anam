using Anam.Engine;

namespace Anam.Experiments;

/// <summary>Fail-closed DAG path certificate for the existing research programs, independent of register values.</summary>
public static class Experiment008D2ControlFlow
{
    /// <summary>Counts a conservative longest path, treating both conditional successors as reachable and COMMIT as terminal even on rejection.</summary>
    public static int Bound(byte[] code)
    {
        new BytecodeVerifier().Verify(code);
        var lengths = new Dictionary<int, int>();
        var widths = new Dictionary<int, int>();
        for (int pc = 0; pc < code.Length;)
        {
            var op = (OpCode)code[pc];
            int width = op switch
            {
                OpCode.Halt or OpCode.BeginEdit => 1,
                OpCode.ReadSpike or OpCode.ReadSource or OpCode.Transmit or OpCode.Commit => 2,
                OpCode.LoadImmediate or OpCode.LoadMemory or OpCode.StoreMemory or OpCode.Move or OpCode.Add or OpCode.Subtract or OpCode.Jump => 3,
                OpCode.GreaterThan or OpCode.JumpIfZero or OpCode.Patch => 4,
                _ => throw new InvalidOperationException("Uncertified opcode " + op)
            };
            widths.Add(pc, width); pc += width;
        }
        foreach (int pc in widths.Keys.OrderDescending())
        {
            var op = (OpCode)code[pc];
            int[] next = op switch
            {
                OpCode.Halt or OpCode.Commit => [],
                OpCode.Jump => [code[pc + 1] | code[pc + 2] << 8],
                OpCode.JumpIfZero => [pc + widths[pc], code[pc + 2] | code[pc + 3] << 8],
                _ => [pc + widths[pc]]
            };
            if (next.Any(n => n <= pc || !lengths.ContainsKey(n))) throw new InvalidOperationException("Non-forward or unterminated control flow");
            lengths[pc] = 1 + (next.Length == 0 ? 0 : next.Max(n => lengths[n]));
        }
        return lengths[0];
    }
}
