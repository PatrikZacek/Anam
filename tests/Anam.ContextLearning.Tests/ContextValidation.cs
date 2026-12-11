using System.IO.Compression;
using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;

namespace Anam.ContextLearning.Tests;

/// <summary>Target-independent integration fixtures; no confirmatory history or target generator is used.</summary>
public static class ContextValidation
{
    private static readonly List<object> Results = [];
    private static StreamWriter _trace = null!;
    private static int _failed;
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    private static string State(NeuralMachine m) => JsonSerializer.Serialize(new { snapshot = m.CaptureProtocolSnapshot(), local = m.ReadLocalPlasticityState(), audit = m.ReadAudit() });
    private static void Trace(string name, NeuralMachine m) => _trace.WriteLine(JsonSerializer.Serialize(new { name, snapshot = m.CaptureProtocolSnapshot(), local = m.ReadLocalPlasticityState(), audit = m.ReadAudit() }));
    private static void Test(string name, Action body)
    {
        try { body(); Results.Add(new { name, status = "PASS" }); }
        catch (Exception e) { _failed++; Results.Add(new { name, status = "FAIL", error = e.ToString() }); }
    }
    private static void Episode(NeuralMachine m, int context, int cue, bool outcome, int gap = 3, int outcomeGap = 4) => Experiment008CNetwork.Episode(m, context, cue, outcome, gap, outcomeGap);
    private static bool Positive(NeuralMachine m, int context, int cue, string condition = "SC", int gap = 3) => Experiment008CNetwork.Probe(m, context, cue, condition, gap) == "positive";

    /// <summary>Runs mechanics only and preserves all test failures in a fresh evidence directory.</summary>
    public static int Run(string[] args)
    {
        if (args.Length != 1 || Directory.Exists(args[0])) throw new ArgumentException("New output directory required.");
        Directory.CreateDirectory(args[0]);
        using var file = new FileStream(Path.Combine(args[0], "traces.jsonl.gz"), FileMode.CreateNew);
        using var gzip = new GZipStream(file, CompressionLevel.Optimal);
        using var writer = new StreamWriter(gzip); _trace = writer;
        Test("local-context-expiry-and-missing-signals", () =>
        {
            var m = Experiment008CNetwork.Create(); Episode(m, 1, 0, true);
            Check(Positive(m, 1, 0, gap: 7), "Delayed cue must use VM context");
            Check(!Positive(m, 1, 0, gap: 19), "Context must expire");
            Check(!Positive(m, -1, 0), "Missing context");
            Check(!Positive(m, 1, -1), "Missing cue");
            Check(!Positive(m, 2, 0), "Unlearned context");
            Check(Experiment008CNetwork.Probe(m, 1, 0, outcomeGap: 2) == "late", "Equal-to-outcome response is late");
            Trace("context", m);
        });
        Test("independent-local-memory-selective-reversal-and-retention", () =>
        {
            foreach (string condition in new[] { "SC", "SSC", "DATA" })
            {
                var m = Experiment008CNetwork.Create(condition);
                // Arbitrary mechanical writes, deliberately not the scientific crossed target family.
                Episode(m, 1, 0, true); Episode(m, 2, 0, true); Episode(m, 1, 1, true);
                Check(Positive(m, 1, 0, condition) && Positive(m, 2, 0, condition) && Positive(m, 1, 1, condition), "Three simultaneous parameters");
                Episode(m, 2, 0, false);
                Check(Positive(m, 1, 0, condition) && !Positive(m, 2, 0, condition) && Positive(m, 1, 1, condition), "One-state update must preserve others");
                Experiment008CNetwork.Advance(m, m.CurrentTick + 32);
                Check(Positive(m, 1, 0, condition), "Retained through rest and fast reset");
                var changes = m.ReadAudit().Where(a => a.Operation == "commit" && a.Success && a.Before != a.After).ToArray();
                if (condition != "DATA")
                {
                    Check(new[] { 3, 4 }.All(id => changes.Any(a => a.Actor == id)), "Both owners modify code");
                    foreach (var change in changes)
                    {
                        Check(change.Origin == "Neuron" && change.Target == change.Actor && change.InstructionOffset >= 0, "Owner/PC provenance");
                        var before = Convert.FromHexString(change.Before); var after = Convert.FromHexString(change.After);
                        Check(before.Length == after.Length && Enumerable.Range(0, before.Length).Where(i => before[i] != after[i]).All(i => i is 2 or 5), "Bounded exact preimage");
                        Check(m.ReadAudit().Any(a => a.Actor == change.Actor && a.Tick == change.Tick && a.Operation == "local-before"), "Local input provenance");
                    }
                    Check(m.ReadAudit().Any(a => a.Actor == 3 && a.Operation == "instruction" && a.InstructionOffset == 0 && a.Tick > changes[0].Tick), "Modified operand subsequently executed");
                }
                else Check(changes.Length == 0, "DATA code immutable");
                Check(m.GetStatistics().Faults == 0, "No VM faults"); Trace(condition, m);
            }
        });
        Test("frozen-missing-outcome-and-decorrelated-controls", () =>
        {
            var frozen = Experiment008CNetwork.Create("S0"); Episode(frozen, 1, 0, true);
            Check(!Positive(frozen, 1, 0), "Frozen learning baseline"); Trace("frozen", frozen);
            foreach (int delay in new[] { 4, 20 })
            {
                var m = Experiment008CNetwork.Create(); Episode(m, 1, 0, delay == 20, outcomeGap: delay);
                Check(!Positive(m, 1, 0), "Missing or outside-window outcome must not teach"); Trace("removed-or-decorrelated-" + delay, m);
            }
        });
        Test("causal-clone-resets-paths-and-owner-removal", () =>
        {
            foreach (string condition in new[] { "SC", "SSC", "DATA" })
            {
                var m = Experiment008CNetwork.Create(condition); var initial = m.CaptureSnapshot();
                var programs = initial.Neurons.Where(n => n.Id is 3 or 4).ToDictionary(n => n.Id, n => Convert.FromHexString(n.Program));
                Episode(m, 1, 0, true); Episode(m, 2, 1, true); string before = State(m);
                Check(Positive(m.CreateLocalIntervention(programs: programs), 1, 0, condition) == (condition == "DATA"), "Program-reset localization");
                Check(!Positive(m.CreateLocalIntervention(cutSource: 3), 1, 0, condition), "Output path causal");
                Check(!Positive(m.CreateLocalIntervention(cutSource: 6), 1, 0, condition), "Context path causal");
                Check(!Positive(m.CreateLocalIntervention(cutSource: 0), 1, 0, condition), "Cue path causal");
                var removed = m.CreateLocalIntervention(removeNeuron: 3);
                Check(!Positive(removed, 1, 0, condition) && Positive(removed, 2, 1, condition), "Independent owner survives removal");
                Check(Positive(m.CreateLocalIntervention(synapses: initial.Synapses), 1, 0, condition), "Initial open synapse reset is null");
                Check(Positive(m.CreateLocalIntervention(clearState: true), 1, 0, condition) == (condition != "DATA"), "Persistent DATA reset localization");
                Check(before == State(m), "No clone leakage"); Trace("causal-" + condition, m);
            }
        });
        Test("capacity-exhaustion-no-hidden-association-alias", () =>
        {
            var m = Experiment008CNetwork.Create(); Episode(m, 1, 0, true); Episode(m, 2, 0, true); Episode(m, 3, 0, true);
            Check(!Positive(m, 3, 0) && Positive(m, 1, 0) && Positive(m, 2, 0), "Only two context slots; unsupported third context rejected"); Trace("capacity-two-contexts", m);
        });
        Test("checkpoint-pending-events-and-delivery-order", () =>
        {
            var m = Experiment008CNetwork.Create(); Experiment008ANetwork.Input(m, 6, 1, 1);
            var copy = m.CaptureCheckpoint().Restore();
            Experiment008CNetwork.Advance(m, 40, (4, 0, (byte)3), (8, 2, (byte)1));
            Experiment008CNetwork.Advance(copy, 40, (4, 0, (byte)3), (8, 2, (byte)1));
            Check(State(m) == State(copy), "Exact pending checkpoint replay");
            var reordered = Experiment008CNetwork.Create();
            Experiment008CNetwork.Advance(reordered, 40, (1, 0, (byte)3), (4, 6, (byte)1), (8, 2, (byte)1));
            Check(!Positive(reordered, 1, 0), "Cue before context cannot acquire retroactively"); Trace("checkpoint", m); Trace("reordered", reordered);
        });
        Test("frozen-core-and-owner-allowlist", () =>
        {
            var m = Experiment008CNetwork.Create(); bool denied = false;
            try { m.Core.InstallProgram(3, Experiment008CPrograms.Owner(), true); } catch (InvalidOperationException) { denied = true; }
            Check(denied, "Core stays frozen");
            Episode(m, 1, 0, true);
            Check(m.ReadProgram(4)[2] == 0 && m.ReadProgram(4)[5] == 0, "One owner cannot overwrite another");
            Check(!m.ReadAudit().Any(a => a.Origin == "Core" && a.Tick > 0), "No online Core intervention"); Trace("ownership", m);
        });
        _trace.Flush();
        using var result = new FileStream(Path.Combine(args[0], "results.json"), FileMode.CreateNew);
        JsonSerializer.Serialize(result, new { version = "008C-C1-v1", status = _failed == 0 ? "MECHANICS_PASS_PENDING_PRESERVATION_AND_RESOURCES" : "C1_FAIL", failed = _failed, tests = Results });
        Console.WriteLine($"C1: {Results.Count - _failed}/{Results.Count} mechanics groups passed. C2 not executed.");
        return _failed == 0 ? 0 : 1;
    }
}
