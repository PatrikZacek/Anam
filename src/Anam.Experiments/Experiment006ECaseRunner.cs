using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Schedules bounded episodes; the VM alone generates candidates and chooses commits.</summary>
public sealed class Experiment006ECaseRunner
{
    /// <summary>Runs one already-frozen machine against training-only scalar feedback, then sealed/no-feedback inputs.</summary>
    public Experiment006ECaseTrace Run(NeuralMachine m, string phase, string condition, string strategy, int seed, byte mask, CancellationToken token)
    {
        if (!m.Core.IsFrozen) throw new InvalidOperationException("Core must be frozen before task assignment.");
        var initial = m.CaptureProtocolSnapshot();
        var library = initial.Machine.Neurons.Select(n => n.Program).Append(Convert.ToHexString(Experiment006SynthesisScaffold.Frame())).ToArray();
        var initialHash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(library)));
        m.Environment.SetCircuitTraining(Experiment006Task.Training(mask));
        var episodes = new List<Experiment006DEpisode>();
        var origins = new List<Experiment006EOrigin>();
        var budget = strategy == "original" ? 64 : 256;
        if (condition != "teacher-only")
        for (ushort episode = 1; episode <= budget; episode++)
        {
            token.ThrowIfCancellationRequested();
            if ((episode & 15) == 0)
            {
                using var process = Process.GetCurrentProcess();
                if (process.WorkingSet64 > 512L * 1024 * 1024) throw new InvalidOperationException("006D sampled 512-MiB memory ceiling.");
            }
            var auditStart = m.ReadAudit().Count;
            var count = m.ReadCircuitAudit().Count; var before = m.GetStatistics().ExecutedInstructions;
            Experiment006CircuitFixture.Activate(m, 0, episode, token: token);
            var attempts = m.ReadCircuitAudit();
            var last = attempts.Count > count ? attempts[^1] : null; var ram = m.ReadMemory(3);
            var best = Experiment006ENetwork.BestScore(m, strategy);
            if (last != null)
            {
                var parent = strategy == "systematic" ? 0 : ram[183] + 256 * ram[184];
                var donor = strategy == "systematic" ? 0 : ram[185] + 256 * ram[186];
                var method = strategy == "systematic" ? "systematic" : ram[188] switch { 0 => "restart", 1 => "substitution", 2 => "reorder", _ => "recombination" };
                origins.Add(new(last.Number, parent, donor, method, strategy == "systematic" ? -1 : ram[187], Convert.ToHexString(ram),
                    Convert.ToHexString(SHA256.HashData(m.ReadProgram(1))),
                    m.ReadAudit().Skip(auditStart).Where(a => a.Operation == "ram-write" && int.TryParse(a.Detail, out var address) &&
                        address >= Experiment006SynthesisScaffold.CellStart && address < Experiment006SynthesisScaffold.CellStart + 12)
                        .Select(a => a.InstructionOffset).ToArray()));
            }
            episodes.Add(new(episode, last?.Number, last?.ExecutionValid, last?.TrainingScore, best,
                m.GetStatistics().ExecutedInstructions - before,
                strategy == "original" ? attempts.Count : ram[238] + 256 * ram[239],
                strategy == "original" ? 0 : ram[240] + 256 * ram[241]));
            if (best == 4) break;
        }
        var code = m.ReadProgram(1); var graph = m.CaptureSnapshot().Synapses;
        var graphIdentity = JsonSerializer.Serialize(graph);
        var heldOut = Experiment006DEvaluation.Run(m, mask, token);
        var unchanged = code.SequenceEqual(m.ReadProgram(1)) && graphIdentity == JsonSerializer.Serialize(m.CaptureSnapshot().Synapses);
        var audits = m.ReadCircuitAudit().ToArray(); var trace = m.ReadAudit().ToArray();
        var unique = audits.Select(a => a.CandidateSha256).Distinct().Count();
        var structures = audits.Where(a => a.ExecutionValid).Select(a => Experiment006SynthesisScaffold.Structure(Convert.FromHexString(a.CandidateHex))).Distinct().Count();
        var behaviors = audits.Where(a => a.ExecutionValid).Select(Experiment006DEvaluation.Behavior).Distinct().Count();
        var novel = code.Length == Experiment006SynthesisScaffold.Frame().Length &&
            Experiment006SynthesisScaffold.Structure(code) != Experiment006SynthesisScaffold.Structure(Experiment006SynthesisScaffold.Frame()) &&
            !library.Contains(Convert.ToHexString(code));
        var ablated = Experiment006DEvaluation.Run(Experiment006DEvaluation.Replica(Experiment006SynthesisScaffold.Frame(), graph), mask, token).Count(r => r.Correct);
        var state = m.ReadMemory(3);
        var prefixEpisodes = episodes.Where(e => e.Number <= 64).ToArray();
        var prefixIds = prefixEpisodes.Where(e => e.CandidateNumber != null).Select(e => e.CandidateNumber!.Value).ToHashSet();
        var prefix = audits.Where(a => prefixIds.Contains(a.Number)).ToArray();
        var duplicates = audits.Length - unique; var ratio = audits.Length == 0 ? 0 : (double)unique / audits.Length;
        var uniqueness = strategy != "systematic" || duplicates == 0;
        var coreUntouched = !trace.Any(e => e.Origin == "Core" && e.Tick > initial.Machine.Statistics.CurrentTick);
        var metrics = new Experiment006DSearchMetrics(episodes.Count,
            strategy == "original" ? audits.Length : state[238] + 256 * state[239],
            audits.Length, unique, duplicates, audits.Length == 0 ? 0 : (double)duplicates / audits.Length,
            strategy == "original" ? 0 : state[240] + 256 * state[241], structures, behaviors,
            audits.Count(a => !a.ExecutionValid), Experiment006ENetwork.BestScore(m, strategy),
            audits.Count(a => a.ExecutionValid && a.TrainingScore == 4),
            audits.Count(a => a.Committed), trace.Count(e => e.Operation == "circuit-commit" && !e.Success),
            trace.Count(e => e.Operation == "recruit" && e.Success), graph.Length, m.GetStatistics().ExecutedInstructions,
            audits.Sum(a => a.Instructions), audits.Sum(a => a.Events), m.GetStatistics().Faults,
            heldOut.Count(r => r.Correct), heldOut.Length, ablated, prefix.Length,
            prefix.Select(a => a.CandidateSha256).Distinct().Count(), prefixEpisodes.LastOrDefault()?.BestScore ?? 0,
            novel, unchanged, coreUntouched, uniqueness);
        var passed = metrics.BestTrainingScore == 4 && metrics.Correct == 16 && structures >= 2 && novel &&
            ablated < metrics.Correct && unchanged && coreUntouched && uniqueness && metrics.Installs > 0 && metrics.LiveFaults == 0;
        var summary = new Experiment006DCaseSummary(phase, condition, strategy, seed, mask, passed, initialHash,
            Convert.ToHexString(SHA256.HashData(code)), metrics);
        var evidence = new Experiment006DCaseTrace(summary, initial, m.CaptureProtocolSnapshot(), audits, trace, episodes.ToArray(), heldOut);
        return new(evidence, origins.ToArray(), Experiment006EAnalysis.Measure(evidence, origins));
    }
}
