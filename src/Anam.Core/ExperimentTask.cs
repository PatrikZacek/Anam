namespace Anam.Core;

/// <summary>One bounded distributed-programming benchmark with hidden generalization inputs.</summary>
public sealed class ExperimentTask
{
    /// <summary>A Core-visible request specifying stages but no prewritten solution.</summary>
    public string Description { get; } =
        "Build a THREE-neuron feed-forward circuit. Stage A must READ an input byte, ADD 11 " +
        "(unsigned 8-bit wraparound), and SEND the result. Stage B must READ that spike, " +
        "SUBTRACT 4 (unsigned 8-bit wraparound), and SEND the result. The third neuron " +
        "must store the received final byte to local RAM address 0. Choose three distinct " +
        "neuron IDs from the available population and connect them A->B->output. Each " +
        "stage must perform its own operation; do not combine both operations on a single neuron.";

    /// <summary>Visible development fixtures used for actionable Core feedback.</summary>
    public IReadOnlyList<byte> TrainingInputs { get; } = [5, 18, 67, 99];

    /// <summary>Evaluation fixtures never included in prompts or retry feedback.</summary>
    public IReadOnlyList<byte> HeldOutInputs { get; } = [1, 29, 111, 170, 201];

    /// <summary>Expected first transformation.</summary>
    public byte AfterFirst(byte input) => unchecked((byte)(input + 11));

    /// <summary>Expected second transformation when input is the previous stage's result.</summary>
    public byte AfterSecond(byte input) => unchecked((byte)(input - 4));

    /// <summary>Expected full network output.</summary>
    public byte Expected(byte input) => AfterSecond(AfterFirst(input));
}
