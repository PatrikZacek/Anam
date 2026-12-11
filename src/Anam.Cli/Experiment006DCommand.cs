using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Anam.Experiments;
namespace Anam.Cli;
/// <summary>Sequential bounded 006D gates and streaming evidence publication.</summary>
internal static class Experiment006DCommand
{
    public static async Task<int> RunAsync(CliOptions options)
    {
        using var process = Process.GetCurrentProcess();
        try { process.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (System.ComponentModel.Win32Exception) { }
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        ConsoleCancelEventHandler handler = (_, e) => { e.Cancel = true; deadline.Cancel(); };
        Console.CancelKeyPress += handler;
        var path = Path.GetFullPath(options.ReportFile ?? "results/experiment-006d-results.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tracePath = Path.Combine(Path.GetDirectoryName(path)!, Path.GetFileNameWithoutExtension(path).Replace("-results", "") + "-traces.json.gz");
        var completed = new List<Experiment006DCaseSummary>();
        var baselines = new List<Experiment006DBaselineSummary>();
        var cpu = process.TotalProcessorTime;
        Experiment006DIntegrityReport? integrity = null;
        Experiment006DSpaceReport? space = null;
        Experiment006DRunSummary? run = null;
        var probes = new List<Experiment006DGenerationReport>();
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
                    if (options.Phase != "a")
                    {
                        foreach (var strategy in new[] { "systematic", "diversity" })
                        {
                            var probe = new Experiment006DGenerationProbe().Run(strategy, options.Seed, deadline.Token);
                            probes.Add(probe); Record("generator-probe", probe);
                            if (!probe.NoLiveFaults || !probe.Resumable || !probe.MatchesIndependentTraversal ||
                                probe.Evaluated == 0 || (double)probe.UniqueEvaluated / probe.Evaluated < (strategy == "systematic" ? 1 : .75))
                                throw new InvalidOperationException("Generator engineering gate failed.");
                        }
                    }
                    if (options.Phase is "c" or "d" or "all")
                    {
                        run = new Experiment006DRunner().Run(options.Seed, options.Phase != "c", true,
                            c => { completed.Add(c.Summary); Record("learner", c); Console.WriteLine($"{c.Summary.Phase} {c.Summary.Seed} {c.Summary.Strategy}/{c.Summary.Condition}: {c.Summary.Metrics.Correct}/16, candidates={c.Summary.Metrics.EvaluatedCandidates}"); },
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
                Version = "006D-v1", options.Phase, options.Seed, Status = status, Error = error,
                Integrity = integrity, Space = space, GeneratorProbes = probes,
                PublicStatus = run?.PublicStatus ?? "NOT_COMPLETED",
                SealedStatus = run?.SealedStatus ?? "NOT_RUN", SealedTasksGenerated = run?.SealedTasksGenerated ?? 0,
                Cases = completed, Baselines = baselines, Measurements = run?.Measurements,
                CpuMilliseconds = (process.TotalProcessorTime - cpu).TotalMilliseconds,
                PeakWorkingSetBytes = process.PeakWorkingSet64,
                ResourceNote = "CPU-only; 60-second cancellation; sampled 512-MiB ceiling, not OS enforcement",
                Origin = "Development-authored generic VM policies; reused 006C neutral communication frame; no live teacher",
                CandidateOrigin = "Neuron 3 VM instructions only; separate host baseline and private witness analysis never supply learner bytes",
                TeacherInteractions = 0, Population = 8, CircuitLimitContractVersion = 2, CandidateCeiling = 256,
                TraceFile = Path.GetFileName(tracePath), TraceSha256 = Convert.ToHexString(SHA256.HashData(trace)),
                Answer = run?.SealedStatus == "PASS" ? "New VM composition passed a new-family sealed task and code ablation." :
                    "No demonstrated solution of an unseen new-family problem; see public/sealed gates and per-case measurements."
            };
            await using var report = File.Create(path);
            await JsonSerializer.SerializeAsync(report, summary, new JsonSerializerOptions { WriteIndented = true });
            Console.WriteLine($"006D: {status}; report: {path}");
            return status == "PASS" ? 0 : 2;
        }
        finally { Console.CancelKeyPress -= handler; }
    }
}
