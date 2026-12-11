using System.Text.RegularExpressions;
namespace Anam.Experiments;
/// <summary>Read-only analysis of measured evidence; never controls network behavior.</summary>
public static class Experiment005Analysis
{
    /// <summary>Builds compact, machine-readable metrics with explicit candidate/work-unit definitions.</summary>
    public static object Summarize(Experiment005Report report) => new
    {
        report.Version, report.Status, report.Failure, report.ScaffoldSha256, report.ScaffoldOrigin,
        report.TeacherInteractions, report.Seeds, report.CpuMilliseconds, report.PeakWorkingSetBytes, report.Criteria,
        MeasurementNotes = new[]
        {
            "Instructions include scratch TRIAL charges attributed to the calling neuron.",
            "BatchCandidates includes repeated code/parameter configurations; ScratchTrials counts TRIAL only.",
            "ConventionalCandidates is serial 4x4 enumeration using the same 100-case training batch, with at most 16 candidates; host instructions are not comparable to VM instructions.",
            "Transfer comparisons exclude the new-family challenge and report both raw episodes and episodes excluding initial topology construction.",
            "CPU and peak working set cover the runner through completion, before report serialization; teacher child process has separate limits.",
            "Task instances are generated after scaffold freeze; public training/evaluation domain design is not cryptographically hidden."
        },
        Cases = report.Cases.Select(c =>
        {
            var trace = c.Episodes.SelectMany(e => e.Trace).Concat(c.EvaluationTrace).ToArray();
            return new
            {
                c.Phase, c.Condition, c.Problem, c.Converged, Episodes = c.Episodes.Count,
                BatchCandidates = c.Episodes.Count, c.EvaluationCorrect, c.EvaluationTotal, c.ChangedDuringEvaluation,
                TrainingInstructions = c.Episodes.Sum(e => e.Instructions),
                TotalInstructions = c.Final.Statistics.ExecutedInstructions - c.Initial.Statistics.ExecutedInstructions,
                Faults = c.Final.Statistics.Faults - c.Initial.Statistics.Faults,
                ProgramModifications = c.Final.Statistics.ProgramWrites - c.Initial.Statistics.ProgramWrites,
                NeuronsRecruited = trace.Count(e => e.Operation == "recruit" && e.Success),
                SynapsesCreated = trace.Count(e => e.Operation == "link-create" && e.Success),
                SynapsesSet = trace.Count(e => e.Operation == "link-set" && e.Success),
                SynapsesRemoved = trace.Count(e => e.Operation == "link-remove" && e.Success),
                ScratchTrials = trace.Count(e => e.Operation == "trial"),
                InvalidScratchTrials = trace.Count(e => e.Operation == "trial" && !e.Success),
                c.ConventionalCandidates, c.ReusedStructure,
                FinalProgrammedNeurons = c.Final.Statistics.ProgrammedNeurons,
                ActiveNeuronIds = c.Final.ActivatedNeuronIds,
                RewardHistory = c.Episodes.Select(e => e.Reward).ToArray(),
                InstructionsByNeuron = trace.Where(e => e.Operation == "activation").GroupBy(e => e.Actor)
                    .ToDictionary(g => g.Key, g => g.Sum(e => long.Parse(Regex.Match(e.Detail, @"instructions=(\d+)").Groups[1].Value)))
            };
        }).ToArray(),
        Transfer = report.Seeds.Select(seed =>
        {
            var fresh = report.Cases.Where(c => c.Phase == "B" && c.Condition == "full" && c.Problem.Seed == seed).ToArray();
            var retained = report.Cases.Where(c => c.Phase == "C" && c.Condition == "retained" && c.Problem.Seed == seed).ToArray();
            return new
            {
                Seed = seed, FreshEpisodes = fresh.Sum(c => c.Episodes.Count), RetainedEpisodes = retained.Sum(c => c.Episodes.Count),
                FreshEpisodesWithoutConstruction = fresh.Sum(c => c.Episodes.Count) - fresh.Length,
                RetainedEpisodesWithoutConstruction = retained.Sum(c => c.Episodes.Count) - (retained.Length > 0 ? 1 : 0),
                FreshInstructions = fresh.Sum(c => c.Episodes.Sum(e => e.Instructions)),
                RetainedInstructions = retained.Sum(c => c.Episodes.Sum(e => e.Instructions)),
                Interpretation = "Fixed learning algorithm; any difference is topology/constant/counter-state reuse, not established strategy transfer"
            };
        }).ToArray()
    };
}