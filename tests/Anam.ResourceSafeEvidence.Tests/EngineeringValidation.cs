using System.IO.Compression;
using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;

namespace Anam.ResourceSafeEvidence.Tests;

/// <summary>Target-independent admission and diagnostic safety certificates; never consumes scientific seeds.</summary>
public static class EngineeringValidation
{
    private static StreamWriter _trace = null!;
    private static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
    private static string Json(object value) => JsonSerializer.Serialize(value);
    private static object State(NeuralMachine m) => new { m.CaptureSnapshot().Neurons, m.CaptureSnapshot().Synapses, m.CaptureSnapshot().PendingEvents, local = m.ReadLocalPlasticityState() };
    private static void Episode(NeuralMachine m, int context, int cue, bool outcome, int phase = 0, int gap = 3, int reveal = 4)
    {
        int offset = m.ReadAudit().Count;
        try { Experiment008DNetwork.Episode(m, context, cue, outcome, phase, gap, reveal); }
        finally { _trace.WriteLine(Json(new { kind = "episode", context, cue, outcome, phase, gap, reveal, state = m.CaptureProtocolSnapshot(), audit = m.ReadAudit().Skip(offset) })); }
        Check(m.GetStatistics().Faults == 0, "Unexplained VM fault");
    }
    /// <summary>Runs isolated engineering fixtures with complete audit traces and durable failure output.</summary>
    public static int Run(string[] args)
    {
        if (args.Length != 1 || Directory.Exists(args[0])) throw new ArgumentException("Fresh output directory required");
        Directory.CreateDirectory(args[0]);
        using var gzip = new GZipStream(File.Open(Path.Combine(args[0], "traces.jsonl.gz"), FileMode.CreateNew), CompressionLevel.Fastest);
        using var writer = new StreamWriter(gzip); _trace = writer;
        var results = new List<object>();
        void Test(string name, Func<object> test) { try { results.Add(new { name, status = "PASS", detail = test() }); } catch (Exception e) { results.Add(new { name, status = "FAIL", error = e.ToString() }); } }
        Test("acyclic-control-flow-all-mutable-operands", () => {
            var original = Experiment008ANetwork.Bare().Options;
            bool rejected = false; try { _ = new NeuralMachine(original with { MaximumAuditRecords = 160000 }); } catch (ArgumentException) { rejected = true; }
            Check(rejected && original.InstructionBudget == 8192 && original.MaximumAuditRecords == 100000 && original.DiagnosticAuditProfileVersion == 0, "Historical defaults changed");
            Check(!Json(original).Contains("DiagnosticAuditProfileVersion"), "Default serialization changed");
            _ = new NeuralMachine(original with { DiagnosticAuditProfileVersion = 2, MaximumAuditRecords = 160000 });
            rejected = false; try { _ = new NeuralMachine(original with { DiagnosticAuditProfileVersion = 2, MaximumAuditRecords = 160001 }); } catch (ArgumentException) { rejected = true; }
            Check(rejected, "New profile upper bound not enforced");
            var bounds = new Dictionary<string, int>();
            foreach (string c in new[] { "C", "D", "L", "N", "S" })
            {
                byte[] code = Experiment008DPrograms.Owner(c); int bound = Experiment008D2ControlFlow.Bound(code); bounds[c] = bound;
                Check(bound < 512, "Instruction allowance not conservative");
                if (c != "D") foreach (int address in new[] { 2, 5 }) foreach (int value in Enumerable.Range(0, 256)) { var variant = code.ToArray(); variant[address] = (byte)value; Check(Experiment008D2ControlFlow.Bound(variant) == bound, "Operand changes CFG"); }
                if (c != "D") foreach (int a in Enumerable.Range(0, 7)) foreach (int b in Enumerable.Range(0, 7)) { var variant = code.ToArray(); variant[2] = (byte)a; variant[5] = (byte)b; Check(Experiment008D2ControlFlow.Bound(variant) == bound, "Reachable joint variant changes CFG"); }
            }
            bounds["relay"] = Experiment008D2ControlFlow.Bound(Experiment008APrograms.Relay()); bounds["readout"] = Experiment008D2ControlFlow.Bound(Experiment008APrograms.Readout()); return bounds;
        });
        Test("all-evidence-transitions-contexts-cues-and-profile-invariance", () => {
            int pairs = 0;
            foreach (string c in new[] { "C", "D" }) foreach (int evidence in Enumerable.Range(-3, 7)) foreach (int context in new[] { 1, 2 }) foreach (int cue in new[] { 0, 1 }) foreach (bool outcome in new[] { false, true })
            {
                var low = Experiment008D2Profile.Create(c); var old = Experiment008DNetwork.Create(c);
                for (int i = 0; i < Math.Abs(evidence); i++) { Episode(low, context, cue, evidence > 0); Episode(old, context, cue, evidence > 0); }
                Episode(low, context, cue, outcome); Episode(old, context, cue, outcome);
                Check(Experiment008DNetwork.Evidence(low, c, context, cue) == Math.Clamp(evidence + (outcome ? 1 : -1), -3, 3), "Transition");
                Check(Json(State(low)) == Json(State(old)) && Json(low.ReadAudit()) == Json(old.ReadAudit()), "Profile changed execution"); pairs++;
            }
            return new { pairs };
        });
        Test("short-long-full-local-state-window-equivalence", () => {
            int pairs = 0;
            foreach (string c in new[] { "C", "D", "L", "N", "S" }) foreach (int phase in Enumerable.Range(0, 4)) foreach (int gap in new[] { 3, 7 }) foreach (int reveal in new[] { 4, 7 }) foreach (bool positive in new[] { false, true })
            {
                var source = Experiment008D2Profile.Create(c); Episode(source, 1, 0, positive);
                var a = Experiment008DNetwork.Clone(source, c); var b = Experiment008DNetwork.Clone(source, c);
                long ct = a.CurrentTick + 1 + phase, qt = ct + gap; var events = new List<(long, int, byte)> { (ct, 6, 1), (qt, 0, 3) }; if (positive) events.Add((qt + reveal, 2, 1));
                int offset = a.ReadAudit().Count;
                Experiment008CNetwork.Advance(a, Experiment008D2Profile.ProbeEnd(ct, qt), events.ToArray()); Experiment008CNetwork.Advance(b, b.CurrentTick + 40, events.ToArray());
                object Relevant(NeuralMachine m) => new { neurons = m.CaptureSnapshot().Neurons.Select(n => new { n.Id, n.Program, n.Memory, n.Candidate, n.SavedProgram }), m.CaptureSnapshot().Synapses, m.CaptureSnapshot().PendingEvents, local = m.ReadLocalPlasticityState(), outputs = m.ReadAudit().Skip(offset).Where(x => x.Operation == "activation" && x.Actor == 5), mutations = m.ReadAudit().Skip(offset).Where(x => x.Origin == "Neuron" && x.Operation is "begin" or "patch" or "commit") };
                _trace.WriteLine(Json(new { kind = "window-pair", c, phase, gap, reveal, positive, shortState = Relevant(a), longState = Relevant(b), shortAudit = a.ReadAudit().Skip(offset), longAudit = b.ReadAudit().Skip(offset) }));
                Check(Json(Relevant(a)) == Json(Relevant(b)), "Short window changed relevant final state"); Check(a.ReadMemory(3)[1] == 0 && a.ReadMemory(3)[2] == 0, "Not ready"); pairs++;
            }
            return new { pairs };
        });
        Test("enforced-instruction-exhaustion-and-rejected-commit", () => {
            var m = new NeuralMachine(Experiment008D2Profile.Create("C").Options); m.Core.InstallProgram(3, Experiment008APrograms.Assemble("loop: JMP loop"), true); m.Core.Freeze(); Experiment008ANetwork.Input(m, 3, 0, 1); m.RunUntil(1);
            Check(m.GetStatistics().ExecutedInstructions == 512 && m.GetStatistics().Faults == 1, "Instruction cap not enforced");
            _trace.WriteLine(Json(new { kind = "expected-instruction-fault", state = m.CaptureProtocolSnapshot(), audit = m.ReadAudit() }));
            var reject = new NeuralMachine(m.Options); byte[] code = Experiment008APrograms.Assemble("CONST R1 9\nCONST R2 8\nBEGIN\nPATCH 2 R2\nCOMMIT R0"); reject.Core.InstallProgram(3, code, true); reject.Core.ConfigureLocalPlasticity(new() { Owner = 3, MutableBytes = [], CodeEnabled = true }); reject.Core.Freeze(); Experiment008ANetwork.Input(reject, 3, 0, 1); reject.RunUntil(1);
            Check(reject.ReadProgram(3).SequenceEqual(code) && reject.ReadAudit().Any(x => x.Operation == "commit" && !x.Success), "Rejected commit publication");
            _trace.WriteLine(Json(new { kind = "rejected-commit", state = reject.CaptureProtocolSnapshot(), audit = reject.ReadAudit() })); return new { enforced = 512, expectedFaults = 1 };
        });
        Test("audit-admission-rejects-before-dequeue", () => {
            var m = Experiment008D2Profile.Create("C", auditCapacity: 1200); bool rejected = false;
            for (int i = 1; i < 100; i++) { Experiment008ANetwork.Input(m, 3, 0, i); string before = Json(State(m)); long delivered = m.GetStatistics().DeliveredSpikes; int count = m.ReadAudit().Count; try { m.RunUntil(i); } catch (InvalidOperationException) { Check(Json(State(m)) == before && delivered == m.GetStatistics().DeliveredSpikes && count == m.ReadAudit().Count, "Partial activation at admission rejection"); rejected = true; break; } }
            Check(rejected && m.ReadAudit().Count <= 1200, "No bounded rejection"); _trace.WriteLine(Json(new { kind = "audit-rejection", state = m.CaptureProtocolSnapshot(), audit = m.ReadAudit() })); return new { audit = m.ReadAudit().Count, reservation = 1064 };
        });
        Test("late-invalid-events-and-checkpoint-continuation", () => {
            foreach (string condition in new[] { "C", "D", "L", "N", "S" })
            {
                var m = Experiment008D2Profile.Create(condition); Episode(m, 1, 0, true);
                var restored = m.CaptureCheckpoint().Restore(); Episode(m, 2, 1, false, 3, 7, 7); Episode(restored, 2, 1, false, 3, 7, 7);
                Check(Json(m.CaptureProtocolSnapshot()) == Json(restored.CaptureProtocolSnapshot()) && Json(m.ReadAudit()) == Json(restored.ReadAudit()), "Checkpoint continuation mismatch");
                var late = Experiment008DNetwork.Clone(m, condition); var absent = Experiment008DNetwork.Clone(m, condition); long start = late.CurrentTick;
                int offset = late.ReadAudit().Count;
                Experiment008CNetwork.Advance(late, start + 40, [(start + 1, 6, 1), (start + 4, 0, 3), (start + 25, 2, 1)]);
                Experiment008CNetwork.Advance(absent, start + 40, [(start + 1, 6, 1), (start + 4, 0, 3)]);
                Check(Experiment008DNetwork.Evidence(late, condition, 1, 0) == Experiment008DNetwork.Evidence(absent, condition, 1, 0), "Late teaching event changed expired association");
                _trace.WriteLine(Json(new { kind = "late-event", condition, audit = late.ReadAudit().Skip(offset), state = late.CaptureProtocolSnapshot() }));
                var invalid = Experiment008DNetwork.Clone(m, condition); offset = invalid.ReadAudit().Count;
                Experiment008CNetwork.Advance(invalid, start + 40, [(start + 1, 6, 0), (start + 4, 0, 3), (start + 8, 2, 1)]);
                Check(!invalid.ReadAudit().Skip(offset).Any(a => a.Operation == "activation" && a.Actor == 5), "Invalid context prediction");
                Check(!invalid.Environment.ScheduleV2(0, 1, 1, invalid.CurrentTick, invalid.CurrentTick + 1), "Invalid past input accepted");
                _trace.WriteLine(Json(new { kind = "invalid-context", condition, audit = invalid.ReadAudit().Skip(offset), state = invalid.CaptureProtocolSnapshot() }));
            }
            return new { representations = 5 };
        });
        bool pass = results.All(r => JsonSerializer.SerializeToElement(r).GetProperty("status").GetString() == "PASS");
        File.WriteAllText(Path.Combine(args[0], "results.json"), Json(new { version = "ANAM-008D-v2", status = pass ? "PASS" : "BLOCKED", results })); return pass ? 0 : 1;
    }
}

