using System.Security.Cryptography;
using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Isolated exhaustive straight-line semantic analysis. Witness bytes remain local and are never returned to learners.</summary>
public sealed class Experiment006FProgramSpace
{
    /// <summary>Analyzes the fixed grammar and validates each intended family with the real VM.</summary>
    public Experiment006DSpaceReport Run(CancellationToken token = default)
    {
        var cellStart = Experiment006SynthesisScaffold.CellStart;
        var cells = Enumerable.Range(0, Experiment006DGrammar.Count).Select(Experiment006DGrammar.Encode).ToArray();
        var verifier = new BytecodeVerifier();
        for (var i = 0; i < cells.Length; i++) verifier.Verify(Experiment006DGrammar.Program(i, 0, 0));
        long unreachable = 0, cycles = 0, combinations = 0;
        foreach (var a in cells) foreach (var b in cells) foreach (var c in cells)
        {
            if ((combinations++ & 4095) == 0) token.ThrowIfCancellationRequested();
            var e0 = Edges(a, 0, cellStart); var e1 = Edges(b, 1, cellStart); var e2 = Edges(c, 2, cellStart);
            var reached = 1;
            for (var i = 0; i < 3; i++) { if ((reached & 1) != 0) reached |= e0; if ((reached & 2) != 0) reached |= e1; if ((reached & 4) != 0) reached |= e2; }
            if ((reached & 7) != 7) unreachable++;
            if ((e1 & 1) != 0) e1 |= e0; if ((e2 & 1) != 0) e2 |= e0;
            if ((e0 & 2) != 0) e0 |= e1; if ((e2 & 2) != 0) e2 |= e1;
            if ((e0 & 4) != 0) e0 |= e2; if ((e1 & 4) != 0) e1 |= e2;
            if (((reached & 1) != 0 && (e0 & 1) != 0) || ((reached & 2) != 0 && (e1 & 2) != 0) || ((reached & 4) != 0 && (e2 & 4) != 0)) cycles++;
        }
        UInt128 initial = 0;
        for (var pair = 0; pair < 4; pair++)
        {
            initial |= (UInt128)(uint)(pair >> 1) << (pair * 32);
            initial |= (UInt128)(uint)(pair & 1) << (pair * 32 + 8);
            initial |= (UInt128)1 << (pair * 32 + 24);
        }
        // Equivalent complete register states can be merged because following straight-line instructions observe only those registers.
        var states = new Dictionary<UInt128, int[]> { [initial] = [] };
        var stateCounts = new List<int>(); var behaviors = new List<int>(); long transitions = 0;
        for (var depth = 1; depth <= 3; depth++)
        {
            var next = new Dictionary<UInt128, int[]>();
            foreach (var (state, prefix) in states)
            for (var cell = 0; cell < 129; cell++)
            {
                if ((transitions++ & 4095) == 0) token.ThrowIfCancellationRequested();
                var result = Transition(state, cells[cell]);
                if (!next.ContainsKey(result)) next[result] = [.. prefix, cell];
            }
            states = next; stateCounts.Add(states.Count);
            behaviors.Add(states.Keys.Select(Output).Distinct().Count());
        }
        var witnesses = new Dictionary<byte, int[]>();
        foreach (var (state, prefix) in states)
        {
            var behavior = Output(state); byte mask = 0; var binary = true;
            for (var i = 0; i < 4; i++) { var value = (byte)(behavior >> (i * 8)); if (value > 1) binary = false; if (value == 1) mask |= (byte)(1 << i); }
            if (binary) witnesses.TryAdd(mask, prefix);
        }
        var proofs = new List<Experiment006DProof>();
        foreach (var (name, mask) in new[] { ("AND", (byte)8), ("OR", (byte)14), ("XOR", (byte)6), ("XNOR", (byte)9), ("NAND", (byte)7), ("NOR", (byte)1), ("Implication", (byte)11), ("ReverseImplication", (byte)13) })
        {
            token.ThrowIfCancellationRequested();
            if (!witnesses.TryGetValue(mask, out var cellsForProof)) { proofs.Add(new(name, mask, false, "", 0)); continue; }
            var code = Experiment006DGrammar.Program(cellsForProof);
            var m = new NeuralMachine(Experiment006CircuitFixture.Options);
            var sensor = new BytecodeAssembler().Assemble(Experiment006SynthesisScaffold.Sensor);
            m.Core.InstallProgram(0, sensor, true, "Analysis-only representability witness validation");
            m.Core.InstallProgram(2, sensor, true, "Analysis-only representability witness validation");
            m.Core.InstallProgram(1, code, true, "Private analysis witness, never a learner input");
            m.Core.Connect(0, 1, 1); m.Core.Connect(2, 1, 1); m.Core.Freeze();
            var correct = Experiment006Task.Evaluate(m, mask, token);
            proofs.Add(new(name, mask, correct == 16, Convert.ToHexString(SHA256.HashData(code)), correct));
        }
        return new(149, combinations, 512L * 512 * 512, combinations - 129L * 129 * 129, unreachable, cycles,
            129L * 129 * 129, stateCounts.ToArray(), behaviors.ToArray(), transitions, witnesses.Count, proofs.ToArray(),
            "Complete static CFG census; exact straight-line semantics on four Boolean inputs via full-state merging. Branching semantic equivalence is not exhaustively enumerated; cycles are potential CFG cycles, not proof of runtime nontermination. No reference bytecode or rankings leave this tool.");
    }

    private static int Edges(byte[] c, int position, int cellStart) => (OpCode)c[0] switch
    {
        OpCode.Jump => 1 << ((c[1] - cellStart) / 4),
        OpCode.JumpIfZero => (1 << (position + 1)) | (1 << ((c[2] - cellStart) / 4)),
        _ => 1 << (position + 1)
    };

    private static UInt128 Transition(UInt128 state, byte[] c)
    {
        UInt128 result = 0;
        Span<byte> r = stackalloc byte[4];
        for (var input = 0; input < 4; input++)
        {
            for (var i = 0; i < 4; i++) r[i] = (byte)(state >> (input * 32 + i * 8));
            switch ((OpCode)c[0])
            {
                case OpCode.Move: r[c[1]] = r[c[2]]; break;
                case OpCode.Add: r[c[1]] = unchecked((byte)(r[c[1]] + r[c[2]])); break;
                case OpCode.Subtract: r[c[1]] = unchecked((byte)(r[c[1]] - r[c[2]])); break;
                case OpCode.GreaterThan: r[c[1]] = (byte)(r[c[2]] > r[c[3]] ? 1 : 0); break;
                case OpCode.LoadImmediate: r[c[1]] = c[2]; break;
            }
            for (var i = 0; i < 4; i++) result |= (UInt128)r[i] << (input * 32 + i * 8);
        }
        return result;
    }

    private static uint Output(UInt128 state)
    {
        uint result = 0;
        for (var input = 0; input < 4; input++) result |= (uint)(byte)(state >> (input * 32 + 16)) << (input * 8);
        return result;
    }
}
