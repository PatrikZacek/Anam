namespace Anam.Engine;

/// <summary>Whether a virtual event carries stimulus data or one-bit environmental evaluation.</summary>
public enum SpikeKind : byte
{
    /// <summary>Ordinary synaptic or external input.</summary>
    Data = 0,

    /// <summary>Single-bit external success/failure feedback, not an expected answer.</summary>
    Feedback = 1
}
