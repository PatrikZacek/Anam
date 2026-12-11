using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Read-only conventional search. Host-generated candidates never enter an experimental learning machine.</summary>
public sealed class Experiment006SearchBaseline
{
    /// <summary>Enumerates the same generic draws and vocabulary outside the VM solely for analysis.</summary>
    public static IEnumerable<byte[]> Candidates(int seed)
    {
        var a = (byte)seed; var b = (byte)((seed >> 8) + 1);
        int Draw(int divisor) { var next = unchecked((byte)(a + b + 1)); a = b; b = next; return next / divisor; }
        for (var count = 0; count < 64; count++)
        {
            var code = Experiment006SynthesisScaffold.Frame();
            for (var cell = 0; cell < 3; cell++)
            {
                var op = Draw(32); var dest = (byte)Draw(64); var left = (byte)Draw(64); var right = (byte)Draw(64);
                var target = (byte)(Experiment006SynthesisScaffold.CellStart + 4 * left);
                byte[] bytes = op switch
                {
                    0 => [0, 0, 0, 0],
                    1 => [(byte)OpCode.Move, dest, left, 0],
                    2 => [(byte)OpCode.Add, dest, left, 0],
                    3 => [(byte)OpCode.Subtract, dest, left, 0],
                    4 => [(byte)OpCode.GreaterThan, dest, left, right],
                    5 => [(byte)OpCode.LoadImmediate, dest, left, 0],
                    6 => [(byte)OpCode.JumpIfZero, dest, target, 0],
                    _ => [(byte)OpCode.Jump, target, 0, 0]
                };
                bytes.CopyTo(code, Experiment006SynthesisScaffold.CellStart + 4 * cell);
            }
            yield return code;
        }
    }

    /// <summary>Runs an independent C# search controller with identical candidate and evaluation ceilings.</summary>
    public Experiment006BaselineResult Run(string phase, int seed, byte mask, CancellationToken token = default)
    {
        var records = new List<Experiment006BaselineCandidate>(); var best = 0; byte[]? bestCode = null;
        foreach (var code in Candidates(seed))
        {
            token.ThrowIfCancellationRequested();
            // Dedicated analysis fixture transcribes this host baseline candidate; never referenced by the learner runner.
            var m = Experiment006CircuitFixture.Create(Experiment006CircuitFixture.Author(code),
                authorOrigin: "Analysis-only host search candidate transcription; excluded from synthesis provenance");
            var sensor = new BytecodeAssembler().Assemble(Experiment006SynthesisScaffold.Sensor);
            m.Core.InstallProgram(0, sensor, true, "Baseline generic predicate sensor");
            m.Core.InstallProgram(2, sensor, true, "Baseline generic predicate sensor");
            m.Core.Freeze(); m.Environment.SetCircuitTraining(Experiment006Task.Training(mask));
            Experiment006CircuitFixture.Activate(m, 0, 1, token: token);
            var result = m.ReadCircuitAudit().Single();
            records.Add(new(records.Count + 1, Convert.ToHexString(code), result.ExecutionValid, result.TrainingScore, result.Instructions));
            if (result.ExecutionValid && result.TrainingScore > best) { best = result.TrainingScore; bestCode = code; }
            if (best == 4) break;
        }
        var correct = 0;
        if (bestCode != null)
        {
            var evaluation = new NeuralMachine(Experiment006CircuitFixture.Options);
            var sensor = new BytecodeAssembler().Assemble(Experiment006SynthesisScaffold.Sensor);
            evaluation.Core.InstallProgram(0, sensor, true, "Read-only baseline evaluation");
            evaluation.Core.InstallProgram(2, sensor, true, "Read-only baseline evaluation");
            evaluation.Core.InstallProgram(1, bestCode, true, "Host baseline's selected program, never supplied to a learner");
            evaluation.Core.Connect(0, 1, 1); evaluation.Core.Connect(2, 1, 1); evaluation.Core.Freeze();
            correct = Experiment006Task.Evaluate(evaluation, mask, token);
        }
        return new(phase, seed, mask, best, correct, 16, records.ToArray());
    }
}
