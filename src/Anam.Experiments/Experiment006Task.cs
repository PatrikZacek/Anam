using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Environment-only Boolean truth-table curriculum. Contains labels, never solution bytecode.</summary>
public static class Experiment006Task
{
    /// <summary>Public raw training pairs; every predicate pattern is observed.</summary>
    public static (byte X, byte Y)[] TrainingPairs => (from x in new byte[] { 0, 128 } from y in new byte[] { 0, 128 } select (x, y)).ToArray();
    /// <summary>Disjoint raw held-out boundary pairs, including every predicate pattern.</summary>
    public static (byte X, byte Y)[] EvaluationPairs => (from x in new byte[] { 1, 127, 129, 255 } from y in new byte[] { 1, 127, 129, 255 } select (x, y)).ToArray();
    /// <summary>Environment label; the learner receives only aggregate training correctness.</summary>
    public static byte Expected(byte mask, byte x, byte y) => (byte)((mask >> ((x > 127 ? 2 : 0) | (y > 127 ? 1 : 0))) & 1);
    /// <summary>Builds copied training-only labels for the frozen network.</summary>
    public static CircuitTrainingCase[] Training(byte mask) => TrainingPairs.Select(pair =>
        new CircuitTrainingCase([new(0, pair.X), new(2, pair.Y)], Expected(mask, pair.X, pair.Y))).ToArray();

    /// <summary>Evaluates a fixed program/topology without rewards or code writes.</summary>
    public static int Evaluate(NeuralMachine machine, byte mask, CancellationToken token = default)
    {
        var correct = 0; ushort epoch = 1000;
        foreach (var (x, y) in EvaluationPairs)
        {
            token.ThrowIfCancellationRequested();
            var end = machine.CurrentTick + 8;
            if (!machine.Environment.ScheduleV2(0, x, epoch, machine.CurrentTick + 1, end) ||
                !machine.Environment.ScheduleV2(2, y, epoch, machine.CurrentTick + 1, end)) throw new InvalidOperationException("Evaluation queue rejected input.");
            machine.RunUntil(end, token);
            var ram = machine.ReadMemory(1);
            if (ram[1] == 1 && (ram[2] | ram[3] << 8) == epoch && ram[0] == Expected(mask, x, y)) correct++;
            epoch++;
        }
        return correct;
    }
}
