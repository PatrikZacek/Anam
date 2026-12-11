namespace Anam.Core;
/// <summary>Versioned response accepted only in the teaching phase.</summary>
public sealed record TeacherLesson(string Protocol, TeacherDemonstration[] Demonstrations, string Strategy);
