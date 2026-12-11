using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Anam.Experiments;
namespace Anam.Cli;
/// <summary>Sequential bounded 006E gates and streaming evidence publication.</summary>
internal static class Experiment006ECommand
{
    public static async Task<int> RunAsync(CliOptions options)
    {
        using var process = Process.GetCurrentProcess();
        try { process.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (System.ComponentModel.Win32Exception) { }
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(180));
        ConsoleCancelEventHandler handler = (_, e) => { e.Cancel = true; deadline.Cancel(); };
        Console.CancelKeyPress += handler;
        var path = Path.GetFullPath(options.ReportFile ?? "results/experiment-006e-results.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (File.Exists(path)) throw new InvalidOperationException("Refusing to overwrite experimental evidence.");
        var tracePath = Path.Combine(Path.GetDirectoryName(path)!, Path.GetFileNameWithoutExtension(path).Replace("-results", "") + "-traces.json.gz");
        if (File.Exists(tracePath)) throw new InvalidOperationException("Refusing to overwrite trace evidence.");
        var completed = new List<Experiment006DCaseSummary>();
        var baselines = new List<Experiment006DBaselineSummary>();
        var cpu = process.TotalProcessorTime;
        Experiment006DIntegrityReport? integrity = null;
        Experiment006DSpaceReport? space = null;
        Experiment006DRunSummary? run = null;
        var analyses = new List<object>();
        string? error = null;
        var status = "BLOCKED";
        try
        {
            using (var file = File.Create(tracePath))
            using (var gzip = new GZipStream(file, CompressionLevel.SmallestSize))
            using (var writer = new Utf8JsonWriter(gzip))
            {
                writer.WriteStartObject();
                writer.WritePropertyName("Records"); writer.WriteStartArray();
                void Record(string kind, object data)
                {
                    writer.WriteStartObject(); writer.WriteString("Kind", kind);
                    writer.WritePropertyName("Data"); JsonSerializer.Serialize(writer, data, data.GetType());
                    writer.WriteEndObject(); writer.Flush();
                }
                try
                {
                    integrity = new Experiment006DIntegrityAudit().Run("docs/Experiment-006-traces.json.gz", deadline.Token);
                    Record("integrity", integrity);
                    if (!integrity.Passed) throw new InvalidOperationException("Original evidence integrity gate failed.");
                    space = new Experiment006DProgramSpace().Run(deadline.Token); Record("space", space);
                    if (!space.Proofs.All(p => p.Representable)) throw new InvalidOperationException("Expressibility gate failed.");
                    status = "PASS";
                    if (options.Phase is "d" or "all")
                    {
                        run = new Experiment006ERunner().Run(options.Seed, options.Phase != "c", true,
                            c => { completed.Add(c.Evidence.Summary); analyses.Add(new { c.Evidence.Summary.Phase, c.Evidence.Summary.Seed, c.Evidence.Summary.Strategy, c.Evidence.Summary.Condition, c.Analysis }); Record("learner", c); Console.WriteLine($"{c.Evidence.Summary.Phase} {c.Evidence.Summary.Seed} {c.Evidence.Summary.Strategy}/{c.Evidence.Summary.Condition}: {c.Evidence.Summary.Metrics.Correct}/16, candidates={c.Evidence.Summary.Metrics.EvaluatedCandidates}"); },
                            b => { baselines.Add(b.Summary); Record("host-baseline", b); }, deadline.Token);
                        status = options.Phase == "c" ? run.PublicStatus : run.SealedStatus == "PASS" ? "PASS" : "FAIL";
                    }
                }
                catch (Exception ex) when (ex is OperationCanceledException or InvalidOperationException)
                { status = "BLOCKED"; error = ex.Message; Record("incomplete", new { Error = error }); }
                finally { writer.WriteEndArray(); writer.WriteEndObject(); writer.Flush(); }
            }
            process.Refresh();
            using var trace = File.OpenRead(tracePath);
            var summary = new
            {
                Version = "006E-v1", options.Phase, options.Seed, Status = status, Error = error,
                Integrity = integrity, Space = space, SemanticAnalyses = analyses,
                PublicStatus = run?.PublicStatus ?? "NOT_COMPLETED",
                SealedStatus = run?.SealedStatus ?? "NOT_RUN", SealedTasksGenerated = run?.SealedTasksGenerated ?? 0,
                Cases = completed, Baselines = baselines, Measurements = run?.Measurements,
                CpuMilliseconds = (process.TotalProcessorTime - cpu).TotalMilliseconds,
                PeakWorkingSetBytes = process.PeakWorkingSet64,
                ResourceNote = "CPU-only; 180-second cancellation; sampled 512-MiB ceiling, not OS enforcement",
                Origin = "Development-authored generic VM policies; reused 006C neutral communication frame; no live teacher",
                CandidateOrigin = "Neuron 3 VM instructions only; separate host baseline and private witness analysis never supply learner bytes",
                TeacherInteractions = 0, Population = 8, CircuitLimitContractVersion = 3, CandidateCeiling = 256,
                TraceFile = Path.GetFileName(tracePath), TraceSha256 = Convert.ToHexString(SHA256.HashData(trace)),
                Answer = run?.SealedStatus == "PASS" ? "New VM composition passed a new-family sealed task and code ablation." :
                    "No demonstrated solution of an unseen new-family problem; see public/sealed gates and per-case measurements."
            };
            await using var report = File.Create(path);
            await JsonSerializer.SerializeAsync(report, summary, new JsonSerializerOptions { WriteIndented = true });
            Console.WriteLine($"006E: {status}; report: {path}");
            return status == "PASS" ? 0 : 2;
        }
        finally { Console.CancelKeyPress -= handler; }
    }
}
