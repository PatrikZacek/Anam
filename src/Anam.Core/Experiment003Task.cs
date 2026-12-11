namespace Anam.Core;

/// <summary>A changed arithmetic target, hidden from the virtual neurons and their learning code.</summary>
public sealed class Experiment003Task
{
    /// <summary>Number of allowed single-bit-feedback training attempts.</summary>
    public int MaximumEpisodes { get; init; } = 32;

    /// <summary>Number of consecutive correct responses required for convergence.</summary>
    public int RequiredCorrectStreak { get; init; } = 3;

    /// <summary>Inputs used for feedback-guided training.</summary>
    public IReadOnlyList<byte> TrainingInputs { get; } = [5, 18, 67, 99, 13, 42];

    /// <summary>Inputs evaluated without feedback after learning, never exposed during training.</summary>
    public IReadOnlyList<byte> HeldOutInputs { get; } = [1, 29, 111, 170, 201];

    /// <summary>The initial certified 002 circuit computes x + 7.</summary>
    public byte InitialExpected(byte input) => unchecked((byte)(input + 7));

    /// <summary>After the environment changes, the desired result is x + 5.</summary>
    public byte NewExpected(byte input) => unchecked((byte)(input + 5));
}
