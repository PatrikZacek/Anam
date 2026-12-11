using System.Text.Json;
using Anam.Core;
using Anam.Experiments;
namespace Anam.Tests;
/// <summary>Offline trust-boundary and controller checks; never call a model.</summary>
internal static class Experiment004TeacherTests
{
    public static async Task<int> RunAllAsync()
    {
        try
        {
            var teacher = new CodexTeacher(); teacher.Freeze();
            try { await teacher.TeachAsync(); throw new Exception("Frozen teacher invoked"); } catch (InvalidOperationException) { }
            Check(teacher.Interactions.Count == 0); Console.WriteLine("PASS Frozen teacher rejects before process launch");
            var lesson = new TeacherLesson("anam-teacher-v1", [new("arithmetic", "HALT", "Deliberately inert"), new("decision", "HALT", "Deliberately inert")], "No learning routine");
            var json = JsonSerializer.Serialize(lesson); TeacherLessonValidator.Parse(json);
            Reject(json.Replace("HALT", "RUN powershell"));
            Reject(json.Replace("anam-teacher-v1", "anam-teacher-v2"));
            Reject(json.Replace("\"Protocol\"", "\"Unknown\""));
            Reject(json.Replace("HALT", new string('x', 16001)));
            Reject(json.Replace("decision", "arithmetic"));
            Console.WriteLine("PASS Teacher protocol, ISA, size and family constraints reject malformed lessons");
            var report = await new Experiment004BRunner().RunAsync(4004, default, lesson);
            Check(report.Status == "completed" && report.TeacherFrozen && report.TeacherInteractions.Count == 0 && report.SealedTasksGeneratedUtc != null);
            Check(report.Tasks.Count == 64 && report.Tasks.All(t => !t.Converged));
            foreach (var family in new[] { "arithmetic", "decision" })
            {
                var reference = report.Tasks.Where(t => t.Phase == "C" && t.Family == family && t.Condition == "full").Select(t => t.Target).ToArray();
                foreach (var condition in report.Tasks.Where(t => t.Phase == "C").Select(t => t.Condition).Distinct())
                    Check(reference.SequenceEqual(report.Tasks.Where(t => t.Phase == "C" && t.Family == family && t.Condition == condition).Select(t => t.Target)));
            }
            Check(report.Tasks.Where(t => t.Condition == "no-feedback").All(t => t.Episodes.All(e => !e.FeedbackDelivered)));
            Check(report.Tasks.Where(t => t.Condition == "no-teacher").All(t => t.ProgrammedNeurons == 0));
            Check(report.Tasks.Where(t => t.Condition is "frozen-programs" or "teacher-only").All(t => t.SelfModifications == 0));
            Check(report.Tasks.All(t => t.InitialSnapshot.CoreFrozen && t.FinalSnapshot.CoreFrozen && t.HoldoutInputs.All(x => x >= 32)));
            Console.WriteLine("PASS All five controls share sealed tasks and preserve attribution; inert lesson fails");
            using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
            var stopped = await new Experiment004BRunner().RunAsync(4004, cancelled.Token, lesson);
            Check(stopped.Status == "cancelled" && stopped.TeacherInteractions.Count == 0);
            Console.WriteLine("PASS Cancelled curriculum returns a bounded diagnostic report");
            Console.WriteLine("All 4 Experiment 004 teacher/controller tests passed."); return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("FAIL 004 teacher/controller: " + ex); return 1; }
    }
    private static void Check(bool value) { if (!value) throw new InvalidOperationException("Invariant failed."); }
    private static void Reject(string json)
    {
        try { TeacherLessonValidator.Parse(json); } catch (Exception ex) when (ex is FormatException or JsonException) { return; }
        throw new Exception("Invalid lesson accepted");
    }
}
