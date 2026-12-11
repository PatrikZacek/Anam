using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Anam.Experiments;
namespace Anam.Cli;

/// <summary>Short CPU-only public pilot with compressed traces and explicit prerequisite gates.</summary>
internal static class Experiment006Command
{
    public static async Task<int> RunAsync(CliOptions options)
    {
        using var process = Process.GetCurrentProcess();
        try { process.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (System.ComponentModel.Win32Exception) { }
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        ConsoleCancelEventHandler handler = (_, e) => { e.Cancel = true; deadline.Cancel(); };
        Console.CancelKeyPress += handler;
        var startCpu = process.TotalProcessorTime;
        try
        {
            var cases = new Experiment006Runner().Run(options.Seed, deadline.Token);
            var a = cases.All(c => c.Passed) ? "PASS" : "FAIL";
            var circuits = options.Phase != "a" && a == "PASS" ? new Experiment006BRunner().Run(deadline.Token) : [];
            var b = circuits.Count == 0 ? "NOT_RUN" : circuits.All(c => c.Passed) ? "PASS" : "FAIL";
            var synthesis = options.Phase == "c" && a == "PASS" && b == "PASS"
                ? new Experiment006SynthesisRunner().Run(options.Seed, deadline.Token) : null;
            process.Refresh();
            var measuredCpu = (process.TotalProcessorTime - startCpu).TotalMilliseconds;
            var measuredPeak = process.PeakWorkingSet64;
            var path = Path.GetFullPath(options.ReportFile ?? "results/experiment-006-results.json");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var tracePath = Path.Combine(Path.GetDirectoryName(path)!, Path.GetFileNameWithoutExtension(path).Replace("-results", "") + "-traces.json.gz");
            await using (var file = File.Create(tracePath))
            await using (var gzip = new GZipStream(file, CompressionLevel.SmallestSize))
                await JsonSerializer.SerializeAsync(gzip, new { Communication = cases, Circuits = circuits, Synthesis = synthesis }, cancellationToken: deadline.Token);
            using var trace = File.OpenRead(tracePath);
            var summary = new
            {
                Version = "006-v4-bounded-synthesis", Phase = options.Phase, Seed = options.Seed,
                Status = options.Phase == "a" ? a : options.Phase == "b" ? b : synthesis?.Status ?? "BLOCKED",
                PhaseA = a, PhaseB = b, PhaseC = synthesis?.Status ?? "NOT_RUN",
                CpuMillisecondsThroughEvaluation = measuredCpu, PeakWorkingSetBytesThroughEvaluation = measuredPeak,
                ResourceNote = "Sampled application metrics before final serialization; CPU-only, not OS hard memory enforcement",
                PrimaryCriterionMet = synthesis?.Status == "PASS",
                Blocker = synthesis == null ? "C not run in hardware-only phase" : synthesis.Interpretation,
                PublicGatePassed = synthesis?.PublicGatePassed,
                SynthesisCases = synthesis?.Cases.Select(c => new { c.Phase, c.Condition, c.Seed, c.TaskMask, c.CandidateCount,
                    c.ExecutableStructures, c.EvaluationCorrect, c.EvaluationTotal, c.NewComposition, c.CodeAblationCorrect,
                    c.EvaluationChangedCodeOrTopology, c.InitialLibrarySha256, c.InstalledProgramSha256,
                    UniqueCandidateCount = c.Attempts.Select(a => a.CandidateSha256).Distinct().Count(),
                    AcceptedCandidates = c.Attempts.Where(a => a.Committed).Select(a => new { a.Number, a.TrainingScore, a.CandidateSha256,
                        Structure = Anam.Experiments.Experiment006SynthesisScaffold.Structure(Convert.FromHexString(a.CandidateHex)) }),
                    Commits = c.Attempts.Count(a => a.Committed), ValidCandidates = c.Attempts.Count(a => a.ExecutionValid),
                    TrialInstructions = c.Attempts.Sum(a => a.Instructions), TrialEvents = c.Attempts.Sum(a => a.Events),
                    Instructions = c.Final.Machine.Statistics.ExecutedInstructions, Links = c.Final.Machine.Statistics.ActiveSynapses,
                    CandidateFailures = c.Attempts.Where(a => !a.ExecutionValid).GroupBy(a => string.IsNullOrEmpty(a.EvaluationStatus) ? a.Status : a.EvaluationStatus).ToDictionary(g => g.Key, g => g.Count()) }),
                Baselines = synthesis?.Baselines.Select(c => new { c.Phase, c.Seed, c.TaskMask, c.BestTrainingScore,
                    c.EvaluationCorrect, c.EvaluationTotal, CandidateCount = c.Candidates.Length, TrialInstructions = c.Candidates.Sum(x => x.Instructions) }),
                CircuitCases = circuits.Select(c => new { c.Name, c.Passed, c.ExecutionValid, c.Committed, c.TrialLeftLiveCircuitIdentical }),
                Origin = "Development-authored A/B fixtures and C generic VM constructor; zero live teacher interactions; baseline host candidates isolated in analysis-only machines",
                TeacherInteractions = 0, LearningClaim = false,
                CommunicationPopulation = 255, CommunicationProgrammedNeurons = 3,
                CircuitPopulation = circuits.Count == 0 ? (int?)null : 8,
                SynthesisPopulation = synthesis == null ? (int?)null : 8,
                SynthesisProgrammedNeurons = synthesis == null ? (int?)null : 4,
                CandidateCount = synthesis?.Cases.Sum(c => c.CandidateCount) ?? circuits.Sum(c => c.Attempts.Length),
                NewInstructionCompositions = synthesis?.Cases.Count(c => c.NewComposition) ?? 0,
                SealedTasksRun = synthesis?.SealedTasksGenerated ?? 0,
                Controls = synthesis == null ? "Not run in hardware phases" : "full/no-code/no-structure/no-feedback/teacher-only and isolated generic host search; same ceilings",
                InitialProgramSha256 = cases.SelectMany(c => c.Initial.Machine.Neurons)
                    .Select(n => n.Program).Distinct().Order()
                    .Select(hex => Convert.ToHexString(SHA256.HashData(Convert.FromHexString(hex)))).ToArray(),
                Passed = cases.Count(c => c.Passed), Total = cases.Count,
                Cases = cases.Select(c => new { c.Schedule, c.Left, c.Right, c.ExpectedReady, c.Passed, Output = c.ReceiverRam[0], Ready = c.ReceiverRam[1], c.Final.Machine.Statistics }),
                TraceFile = Path.GetFileName(tracePath), TraceSha256 = Convert.ToHexString(SHA256.HashData(trace)),
                Answer = synthesis?.Interpretation ?? "No synthesis claim in hardware phases. A/B execute explicitly development-authored fixtures."
            };
            await using (var file = File.Create(path))
                await JsonSerializer.SerializeAsync(file, summary, new JsonSerializerOptions { WriteIndented = true }, deadline.Token);
            Console.WriteLine($"006{options.Phase.ToUpperInvariant()}: {summary.Status}; A={a} ({summary.Passed}/{summary.Total}); B={b}; C={synthesis?.Status ?? "NOT_RUN"}; {synthesis?.Interpretation}");
            Console.WriteLine("Report: " + path);
            return summary.Status == "PASS" ? 0 : 2;
        }
        finally { Console.CancelKeyPress -= handler; }
    }
}
