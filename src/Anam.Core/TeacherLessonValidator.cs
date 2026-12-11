using System.Text.Json;
using System.Text.Json.Serialization;
using Anam.Engine;
namespace Anam.Core;
/// <summary>Validates untrusted teacher JSON and bounded virtual ISA without executing host code.</summary>
public static class TeacherLessonValidator
{
    /// <summary>Accepts exactly two demonstrations in protocol v1.</summary>
    public static TeacherLesson Parse(string json)
    {
        if (json.Length > 40000) throw new FormatException("Teacher response too large.");
        var lesson = JsonSerializer.Deserialize<TeacherLesson>(json, new JsonSerializerOptions
        { PropertyNameCaseInsensitive = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, MaxDepth = 8 })
            ?? throw new FormatException("Missing lesson.");
        if (lesson.Protocol != "anam-teacher-v1" || lesson.Demonstrations is not { Length: 2 } ||
            string.IsNullOrWhiteSpace(lesson.Strategy) || lesson.Strategy.Length > 4000 ||
            !lesson.Demonstrations.Select(d => d.Family).Order().SequenceEqual(new[] { "arithmetic", "decision" }))
            throw new FormatException("Invalid lesson protocol or families.");
        foreach (var demo in lesson.Demonstrations)
        {
            if (string.IsNullOrWhiteSpace(demo.Assembly) || demo.Assembly.Length > 16000 ||
                string.IsNullOrWhiteSpace(demo.Explanation) || demo.Explanation.Length > 4000)
                throw new FormatException("Invalid demonstration bounds.");
            new BytecodeVerifier().Verify(new BytecodeAssembler().Assemble(demo.Assembly, 512));
        }
        return lesson;
    }
}
