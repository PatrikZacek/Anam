namespace Anam.Experiments;
/// <summary>Independent audit of original 006C evidence; no original record is changed.</summary>
public sealed record Experiment006DIntegrityReport(bool Passed, string SourceTraceSha256, string ProgramSha256,
    int RecordedCorrect, int ReconstructedCorrect, bool ActivationTraceMatches, bool FinalMemoryMatches,
    bool FreshAndStatefulMatch, string Finding, Experiment006DIntegrityRow[] Rows);
