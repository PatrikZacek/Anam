namespace Anam.Experiments;
/// <summary>One original held-out stimulus replayed both statefully and in a fresh VM.</summary>
public sealed record Experiment006DIntegrityRow(int Index, ushort Correlation, byte X, byte Y,
    byte LeftPredicate, byte RightPredicate, byte Expected, byte Output, byte FreshOutput, bool Ready, bool Correct);
