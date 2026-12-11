using System.Diagnostics;
using System.Text.Json;
using Anam.Experiments;
using Anam.Core;
namespace Anam.Cli;
/// <summary>Bounded CPU-only Experiment 004 command with Ctrl+C cancellation and durable reports.</summary>
internal static class Experiment004Command
{
    public static async Task<int> RunAsync(CliOptions options)
    {
        using var process = Process.GetCurrentProcess();
        try { process.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (System.ComponentModel.Win32Exception) { }
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(options.Phase == "a" ? 20 : 180));
        ConsoleCancelEventHandler handler = (_, e) => { e.Cancel = true; cancellation.Cancel(); };
        Console.CancelKeyPress += handler;
        try
        {
            object report; int exit;
            if (options.Phase == "a")
            {
                var result = new Experiment004ARunner().Run(cancellation.Token); report = result; exit = result.Passed ? 0 : 2;
                Console.WriteLine($"004A hardware probes: {result.Cases.Count(c => c.Passed)}/{result.Cases.Count}. This is not a learning claim.");
            }
            else
            {
                TeacherLesson? replay = null;
                if (options.Provider == "replay")
                {
                    var saved = JsonSerializer.Deserialize<Experiment004BReport>(await File.ReadAllTextAsync(options.SeedPlanFile!));
                    replay = saved?.Lesson ?? throw new FormatException("Replay requires a 004B report containing the original lesson.");
                }
                var result = await new Experiment004BRunner().RunAsync(options.Seed, cancellation.Token, replay); report = result; exit = result.Status == "completed" ? 0 : 2;
                Console.WriteLine($"004B: {result.Status}; teacher calls={result.TeacherInteractions.Count}; tasks={result.Tasks.Count}; {result.Blocker}");
                foreach (var group in result.Tasks.Where(t => t.Phase == "C").GroupBy(t => t.Condition))
                    Console.WriteLine($"{group.Key}: adapted={group.Count(t => t.Converged && t.HoldoutPassed == t.HoldoutTotal && t.Faults == 0 && !t.ChangedDuringHoldout)}/{group.Count()}");
            }
            var path = Path.GetFullPath(options.ReportFile ?? $"results/experiment-004{options.Phase}.json");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(report, report.GetType(), new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine("Report: " + path); return exit;
        }
        finally { Console.CancelKeyPress -= handler; }
    }
}
