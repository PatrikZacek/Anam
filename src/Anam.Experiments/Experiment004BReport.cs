using Anam.Core;
namespace Anam.Experiments;
/// <summary>Controlled pilot evidence; completion never implies a meta-learning claim.</summary>
public sealed record Experiment004BReport(string Experiment, string Status, string? Blocker, int Seed, bool TeacherFrozen,
    DateTimeOffset? SealedTasksGeneratedUtc, string Interpretation, string LessonOrigin, TeacherLesson? Lesson,
    IReadOnlyList<TeacherInteraction> TeacherInteractions, IReadOnlyList<Experiment004TaskResult> Tasks,
    double CpuMilliseconds, long PeakWorkingSetBytes);
