using System.Diagnostics;
using System.Text.Json;
using Anam.Core;
using Anam.Experiments;
namespace Anam.Cli;
/// <summary>CPU-only finite 005 experiment with immutable lesson replay and cancellation.</summary>
internal static class Experiment005Command
{
    public static async Task<int> RunAsync(CliOptions options)
    {
        using var process = Process.GetCurrentProcess();
        try { process.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (System.ComponentModel.Win32Exception) { }
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(180));
        ConsoleCancelEventHandler handler = (_, e) => { e.Cancel = true; cancellation.Cancel(); };
        Console.CancelKeyPress += handler;
        var teacher = new CodexTeacher(); TeacherLesson? lesson = null; Experiment005Report? report = null; string? failure = null;
        var path = Path.GetFullPath(options.ReportFile ?? "results/experiment-005.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var json = new JsonSerializerOptions { WriteIndented = true };
        try
        {
            Experiment005Scaffold? accepted = null;
            if (options.Provider == "codex")
            {
                lesson = await teacher.TeachAsync(cancellation.Token, Experiment005Curriculum.Create());
                accepted = new Experiment005Scaffold(lesson, "Preauthored development-Codex scaffold accepted/transcribed via ChatGPT-authenticated Codex CLI; not independent CLI invention");
                if (accepted.Sha256 != new Experiment005Scaffold().Sha256)
                    throw new FormatException("Acceptance-only teacher changed the supplied scaffold; no repair/retry is permitted.");
            }
            else if (options.Provider == "replay")
            {
                var saved = JsonSerializer.Deserialize<Experiment005Run>(await File.ReadAllTextAsync(options.SeedPlanFile!, cancellation.Token));
                lesson = saved?.Lesson ?? throw new FormatException("Replay requires a saved 005 lesson envelope.");
                accepted = new Experiment005Scaffold(lesson, "Offline immutable lesson replay; original algorithm preauthored by development Codex");
                if (saved?.Experiment != null && accepted.Sha256 != saved.Experiment.ScaffoldSha256)
                    throw new FormatException("Lesson checksum mismatch.");
            }
            teacher.Freeze();
            // Durable freeze artifact is written BEFORE generating or observing sealed tasks.
            await File.WriteAllTextAsync(path + ".lesson.json", JsonSerializer.Serialize(new Experiment005Run(lesson, teacher.Interactions, null, null), json));
            report = new Experiment005Runner().Run(options.Seed, options.Phase == "a", cancellation.Token, accepted, teacher.Interactions.Count);
            failure = report.Failure;
        }
        catch (Exception ex) when (ex is OperationCanceledException or InvalidOperationException or FormatException or IOException)
        { failure = ex.Message; }
        finally { teacher.Freeze(); Console.CancelKeyPress -= handler; }
        // Stream the large audit report; avoid building a second full-size UTF-16 JSON string.
        await using (var stream = File.Create(path))
            await JsonSerializer.SerializeAsync(stream, new Experiment005Run(lesson, teacher.Interactions, report, failure), json);
        if (report != null)
            await File.WriteAllTextAsync(path + ".summary.json", JsonSerializer.Serialize(Experiment005Analysis.Summarize(report), json));
        Console.WriteLine($"005: {report?.Status ?? "blocked"}; teacher calls={teacher.Interactions.Count}; cases={report?.Cases.Count ?? 0}; {failure}");
        if (report != null) foreach (var criterion in report.Criteria) Console.WriteLine($"{criterion.Key}: {criterion.Value}");
        Console.WriteLine("Report: " + path);
        return report?.Status == "completed" && failure == null ? 0 : 2;
    }
}