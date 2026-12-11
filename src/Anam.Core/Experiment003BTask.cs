namespace Anam.Core;

/// <summary>
/// Versioned 003B benchmark. Sealed targets are owned only by the evaluator;
/// the programmer receives only ISA limits, the search domain and development feedback.
/// </summary>
public sealed class Experiment003BTask
{
    /// <summary>Initial Stage B coefficient in the certified Experiment 002 circuit.</summary>
    public const byte InitialCoefficient = 4;

    /// <summary>Maximum coefficient in this bounded-search benchmark.</summary>
    public const byte MaximumCoefficient = 15;

    /// <summary>Number of attempts allowed to find the coefficient using single-bit feedback.</summary>
    public int MaximumEpisodes { get; init; } = 20;

    /// <summary>Consecutive correct answers before stopping training.</summary>
    public int RequiredCorrectStreak { get; init; } = 2;

    /// <summary>Seed for reproducible environment input streams.</summary>
    public int Seed { get; init; } = 3003;

    /// <summary>Targets used for Core-visible development feedback. Never policy source code.</summary>
    public IReadOnlyList<byte> DevelopmentCoefficients { get; } = [6, 2];

    /// <summary>Unknown targets evaluated ONCE after the policy is frozen and accepted.</summary>
    public IReadOnlyList<byte> SealedCoefficients { get; } = [1, 9, 0, 13, 7];

    /// <summary>Independent input values evaluated after each learning episode without feedback.</summary>
    public IReadOnlyList<byte> HoldoutInputs { get; } = [21, 55, 109, 171, 202];

    /// <summary>Expected output for one trained subtract coefficient.</summary>
    public static byte Expected(byte input, byte targetCoefficient) =>
        unchecked((byte)(input + 11 - targetCoefficient));

    /// <summary>Generates deterministic non-repeating environmental stimuli, not shown to Core.</summary>
    public byte TrainingInput(byte coefficient, int episode)
    {
        // Defined arithmetic rather than runtime RNG: reproducible across SDK versions.
        var number = (uint)Seed ^ ((uint)coefficient * 0x9E3779B9u) ^
            ((uint)(episode + 1) * 0x85EBCA6Bu);
        number ^= number >> 16;
        number *= 0x7FEB352Du;
        number ^= number >> 15;
        return (byte)(20 + number % 181);
    }
}
