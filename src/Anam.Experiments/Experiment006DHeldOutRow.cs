namespace Anam.Experiments;
/// <summary>Actual no-feedback held-out execution result, retained to permit direct scoring audits.</summary>
public sealed record Experiment006DHeldOutRow(byte X, byte Y, byte Expected, byte Output, bool Ready, bool Correct);
