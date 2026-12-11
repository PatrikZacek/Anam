namespace Anam.Experiments;
/// <summary>Measured evidence and explicitly scoped acceptance decisions.</summary>
public sealed record Experiment005Report(string Version, string Status, string? Failure, string ScaffoldSha256,
    string ScaffoldOrigin, string LeftProgramHex, string RightProgramHex, int TeacherInteractions,
    int[] Seeds, double CpuMilliseconds, long PeakWorkingSetBytes, IReadOnlyDictionary<string, string> Criteria,
    IReadOnlyList<Experiment005Case> Cases);