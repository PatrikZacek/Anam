// Opt-in benchmark for Teach Anam to Draw.
//
//   dotnet run --project playground/tools/DrawingBench -c Release -- --side 8 --repetitions 5 --out bench.json
//
// One repetition warms up 4 fresh episodes, times 24 fresh episodes (seeds 173 through 196), warms up 40 redraws
// and times 256. The report gives each repetition and the median of each statistic across repetitions as JSON on
// standard output, or in the --out file. Ctrl+C cancels between runs. Construction is never timed.
using System.Text.Json;
using Anam.Playground.Drawing;

int side = 8, repetitions = 5;
string? output = null;
string device = "native, unlabeled";
for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--side": side = int.Parse(args[++i], System.Globalization.CultureInfo.InvariantCulture); break;
        case "--repetitions": repetitions = int.Parse(args[++i], System.Globalization.CultureInfo.InvariantCulture); break;
        case "--out": output = args[++i]; break;
        case "--device": device = args[++i]; break;
        default: Console.Error.WriteLine($"Unknown argument {args[i]}. Use --side 8|16|32, --repetitions N, --out FILE, --device LABEL."); return 2;
    }
}

using var cancel = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancel.Cancel(); };

var reports = new List<BenchReport>();
try
{
    for (int r = 0; r < repetitions; r++)
    {
        Console.Error.WriteLine($"Repetition {r + 1} of {repetitions} on {side} × {side}…");
        reports.Add(DrawingBenchmark.RunAll(side, device, cancel.Token));
    }
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine($"Cancelled after {reports.Count} complete repetitions.");
    if (reports.Count == 0) return 1;
}

static double Median(IEnumerable<double> values) { var v = values.Order().ToArray(); return v.Length % 2 == 1 ? v[v.Length / 2] : (v[v.Length / 2 - 1] + v[v.Length / 2]) / 2; }
object? MedianOf(Func<BenchReport, BenchStats?> pick)
{
    var stats = reports.Select(pick).OfType<BenchStats>().ToList();
    if (stats.Count == 0) return null;
    return new
    {
        kind = stats[0].Kind, repetitions = stats.Count, count = stats[0].Count,
        p50Ms = Median(stats.Select(s => s.P50Ms)), p95Ms = Median(stats.Select(s => s.P95Ms)), meanMs = Median(stats.Select(s => s.MeanMs)),
        perSecond = Median(stats.Select(s => s.PerSecond)), eventsPerRun = Median(stats.Select(s => s.EventsPerRun)),
        instructionsPerRun = Median(stats.Select(s => s.InstructionsPerRun)), ticksPerRun = Median(stats.Select(s => s.TicksPerRun)),
        attemptsPerRun = Median(stats.Select(s => s.AttemptsPerRun)),
    };
}

var summary = new
{
    metadata = reports[0].Metadata,
    completeRepetitions = reports.Count,
    median = new { firstExposure = MedianOf(r => r.FirstExposure), episodes = MedianOf(r => r.Episodes), redraws = MedianOf(r => r.Redraws) },
    repetitions = reports.Select(r => new { r.FirstExposure, r.Episodes, r.Redraws }),
};
var json = JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
if (output != null) { File.WriteAllText(output, json); Console.Error.WriteLine($"Wrote {output}."); }
else Console.WriteLine(json);
return 0;
