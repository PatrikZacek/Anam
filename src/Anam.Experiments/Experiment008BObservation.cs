namespace Anam.Experiments;
/// <summary>Read-only probe result. Expected is analysis-only and never delivered to the VM.</summary>
public sealed record Experiment008BObservation(string Stage,string Intervention,int Cue,int Phase,int Gap,bool Expected,bool Predicted,int? Latency,bool ReferencePredicted);
