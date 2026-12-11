namespace Anam.Experiments;
/// <summary>One externally scheduled cue opportunity; timing is relative to its forty-tick slot.</summary>
public sealed record Experiment008BOpportunity(int Index,int Cue,int CueOffset,int Gap,int? OutcomeOffset);
