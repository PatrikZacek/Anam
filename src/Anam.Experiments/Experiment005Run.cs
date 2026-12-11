using Anam.Core;
namespace Anam.Experiments;
/// <summary>Durable teacher provenance, immutable replay lesson and optional measured experiment.</summary>
public sealed record Experiment005Run(TeacherLesson? Lesson, IReadOnlyList<TeacherInteraction> TeacherInteractions,
    Experiment005Report? Experiment, string? Failure);