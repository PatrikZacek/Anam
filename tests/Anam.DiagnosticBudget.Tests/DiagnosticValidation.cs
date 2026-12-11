using System.Text.Json;
using Anam.Experiments;

namespace Anam.DiagnosticBudget.Tests;

/// <summary>Development-only resource and shortened-observation validation, never a confirmatory execution.</summary>
public static class DiagnosticValidation
{
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    /// <summary>Requires a new destination; all conditions use one specified audit profile.</summary>
    public static int Run(string[] args)
    {
        if (args.Length < 2 || Directory.Exists(args[1])) throw new ArgumentException("fixtures|cases NEW_DIRECTORY [auditLimit]");
        Directory.CreateDirectory(args[1]);
        using var trace = new Experiment008C1BTrace(Path.Combine(args[1], "traces.jsonl.gz"));
        var results = new List<object>(); bool pass = true;
        if (args[0] == "fixtures")
        {
            try
            {
                int pairs = 0;
                foreach (string condition in new[] { "S0", "SC", "SSC", "DATA" })
                {
                    var m = Experiment008CNetwork.Create(condition);
                    foreach (int context in new[] { 1, 2 }) foreach (int cue in new[] { 0, 1 }) Experiment008CNetwork.Episode(m, context, cue, true);
                    foreach (int phase in Enumerable.Range(0, 4)) foreach (int gap in new[] { 3, 7, 11, 19 }) foreach (int reveal in new[] { 2, 4 })
                    {
                        string unchanged = Experiment008C1BDiagnostics.Fingerprint(m);
                        var a = Experiment008CNetwork.ProbeClone(m, condition); var b = Experiment008CNetwork.ProbeClone(m, condition);
                        var shortWork = new Experiment008C1BWork(); var fullWork = new Experiment008C1BWork();
                        var ar = Experiment008C1BDiagnostics.Run(a, 1, 0, phase, gap, reveal, "fixture", "short", shortWork, trace);
                        var br = Experiment008C1BDiagnostics.Run(b, 1, 0, phase, gap, reveal, "fixture", "legacy", fullWork, trace, legacy: true);
                        var aj = JsonSerializer.SerializeToElement(ar); var bj = JsonSerializer.SerializeToElement(br);
                        Check(aj.GetProperty("response").GetString() == bj.GetProperty("response").GetString(), "Response mismatch");
                        Check(aj.GetProperty("outputs").GetRawText() == bj.GetProperty("outputs").GetRawText(), "Output times mismatch");
                        foreach (int id in Enumerable.Range(0, 8))
                        {
                            Check(a.ReadMemory(id).SequenceEqual(b.ReadMemory(id)), "RAM expiration mismatch");
                            Check(a.ReadProgram(id).SequenceEqual(b.ReadProgram(id)), "Code mismatch");
                        }
                        Check(JsonSerializer.Serialize(a.CaptureSnapshot().Synapses) == JsonSerializer.Serialize(b.CaptureSnapshot().Synapses), "Synapse mismatch");
                        Check(unchanged == Experiment008C1BDiagnostics.Fingerprint(m), "Leakage");
                        Check(shortWork.Total[0] <= fullWork.Total[0] && shortWork.Total[2] <= fullWork.Total[2], "Short observation costs more");
                        var tail = b.ReadAudit().Where(e => e.Tick > a.CurrentTick);
                        Check(!tail.Any(e => e.Operation is "commit" or "patch" || e.Operation == "activation" && e.Actor == 5), "Relevant tail observation omitted");
                        pairs++;
                    }
                }
                Check(Experiment008C1BDiagnostics.Classify([], 10, 14, true) == "none", "Silence");
                Check(Experiment008C1BDiagnostics.Classify([12], 10, 14, true) == "positive", "Valid positive");
                Check(Experiment008C1BDiagnostics.Classify([14], 10, 14, true) == "late", "Boundary late");
                Check(Experiment008C1BDiagnostics.Classify([15], 10, 14, true) == "late", "Strictly late");
                Check(Experiment008C1BDiagnostics.Classify([12, 13], 10, 14, true) == "invalid", "Ambiguity");
                Check(Experiment008C1BDiagnostics.Classify([10], 10, 14, true) == "invalid", "Before cue boundary");
                Check(Experiment008C1BDiagnostics.Classify([12], 10, 14, false) == "invalid", "No cue");
                // Two different clones charged to the same ledger cannot restart the allowance.
                var ledger = new Experiment008C1BWork(1); var empty = Experiment008CNetwork.Create().GetStatistics();
                ledger.Add("a", empty, empty, 0); bool rejected = false;
                try { ledger.Add("b", empty, empty, 0); } catch (InvalidOperationException) { rejected = true; }
                Check(rejected && ledger.Total[3] == 2, "Ledger reset loophole");
                results.Add(new { status = "PASS", equivalentWindowPairs = pairs, classifierCases = 7, cumulativeLedgerTest = true });
            }
            catch (Exception e) { pass = false; results.Add(new { status = "BLOCKED", error = e.ToString() }); }
        }
        else if (args[0] == "cases")
        {
            int limit = args.Length >= 3 ? int.Parse(args[2]) : 100000;
            if (limit is not (100000 or 200000)) throw new ArgumentException("Unregistered diagnostic profile");
            int[] histories = args.Length == 4 ? [int.Parse(args[3])] : Enumerable.Range(0, 4).ToArray();
            if (histories.Any(h => h < 0 || h > 3)) throw new ArgumentException("Engineering histories 0..3 only");
            foreach (int history in histories) foreach (string condition in new[] { "S0", "SC", "SSC", "DATA", "SHUFFLED" })
            {
                var result = new Experiment008C1BCase(condition, history, limit, trace).Run(); results.Add(result);
                var item = JsonSerializer.SerializeToElement(result);
                if (item.GetProperty("status").GetString() != "PASS") pass = false;
                Console.WriteLine($"history={history} condition={condition} status={item.GetProperty("status").GetString()}");
            }
        }
        else throw new ArgumentException("Unknown mode");
        using var stream = new FileStream(Path.Combine(args[1], "results.json"), FileMode.CreateNew);
        JsonSerializer.Serialize(stream, new { version = "008C1B-v1", mode = args[0], status = pass ? "PASS" : "BLOCKED", confirmatory = false, results });
        return pass ? 0 : 1;
    }
}
