namespace Anam.Experiments;
/// <summary>One externally clocked activation; candidate bytes, decisions and progress are generated only by the VM.</summary>
public sealed record Experiment006DEpisode(int Number, int? CandidateNumber, bool? ExecutionValid, byte? TrainingScore,
    byte BestScore, long VmInstructions, int RawGenerated, int LocallyRejectedDuplicates);
