namespace Anam.Engine;

public sealed partial class NeuralMachine
{
    private void ClearBehaviorResponse(int author)
    {
        if (_circuitLimits is { BehaviorVersion: > 0 } limits)
            Array.Clear(_neurons[author].Memory, limits.BehaviorAddress, limits.BehaviorBytes);
    }

    private void WriteBehaviorResponse(int author, bool valid, IReadOnlyList<CircuitEvaluation> observations, long instructions)
    {
        if (_circuitLimits is { BehaviorVersion: 2 } joint)
        {
            BehaviorResponseV2.Write(_neurons[author].Memory.AsSpan(joint.BehaviorAddress, joint.BehaviorBytes), 2,
                joint.BehaviorCapacity, joint.OutputEndpoints!, observations.Where((_, i) => i % 2 == 0).Select(e => e.Outputs ?? []).ToArray(), valid);
            return;
        }
        if (_circuitLimits is not { BehaviorVersion: 1 } limits || !valid ||
            _training.Length > limits.BehaviorCapacity || instructions > ushort.MaxValue) return;
        var ram = _neurons[author].Memory; var start = limits.BehaviorAddress;
        ram[start] = 1; ram[start + 1] = (byte)_training.Length;
        for (var i = 0; i < _training.Length; i++)
        {
            var sample = observations[2 * i];
            ram[start + 2 + 2 * i] = sample.Ready ? sample.Output : (byte)0;
            ram[start + 3 + 2 * i] = sample.Ready ? (byte)1 : (byte)0;
        }
        var cost = start + 2 + 2 * limits.BehaviorCapacity;
        ram[cost] = (byte)instructions; ram[cost + 1] = (byte)(instructions >> 8);
    }
}
