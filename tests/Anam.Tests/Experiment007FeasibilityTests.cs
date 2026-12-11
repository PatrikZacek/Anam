using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;

namespace Anam.Tests;

/// <summary>Private engineering witnesses and counterexamples. Never used by a learner or search policy.</summary>
internal static class Experiment007FeasibilityTests
{
    /// <summary>Runs isolated feasibility checks, optionally saving deterministic compressed engineering evidence.</summary>
    public static int RunAll(string? evidencePath = null)
    {
        try
        {
            var process = Process.GetCurrentProcess();
            var cpu = process.TotalProcessorTime;
            var timer = Stopwatch.StartNew();
            var records = new List<object>();
            var checks = new List<string>();
            void Check(bool value, string name)
            {
                if (!value) throw new InvalidOperationException(name);
                checks.Add(name);
            }

            var first = Evaluate();
            var replay = Evaluate();
            Check(first == replay, "fresh VM exact full evidence replay");
            Check(first.Correct == 20, "host-assembled complete witness: training 4/4 and held-out 16/16");
            records.Add(JsonSerializer.Deserialize<JsonElement>(first.Evidence));
            foreach (var mode in new[] { "neutral-sum", "neutral-carry", "route-sum", "route-carry", "swapped" })
            {
                var ablation = Evaluate(mode);
                Check(ablation.Correct < 20, "causal/identity control: " + mode);
                records.Add(new { Kind = mode, ablation.Correct, Evidence = JsonSerializer.Deserialize<JsonElement>(ablation.Evidence) });
            }
            var reversed = Evaluate(reverse: true);
            Check(reversed.Correct == 20, "reverse input arrival order");
            records.Add(JsonSerializer.Deserialize<JsonElement>(reversed.Evidence));
            var duplicate = Evaluate(duplicates: true);
            Check(duplicate.Correct == 20, "duplicate sensor transmissions suppressed");
            records.Add(JsonSerializer.Deserialize<JsonElement>(duplicate.Evidence));

            var delayed = Create();
            Schedule(delayed, 0, 128, 1, 1, 8);
            Schedule(delayed, 2, 128, 1, 5, 8);
            delayed.RunUntil(7);
            Check(Ready(delayed, 1, 1) && Ready(delayed, 4, 1), "delayed same-correlation inputs complete");
            records.Add(new { Kind = "Delayed", Final = delayed.CaptureProtocolSnapshot(), Audit = delayed.ReadAudit() });

            var expired = Create();
            Schedule(expired, 0, 128, 1, 1, 1);
            Schedule(expired, 2, 128, 1, 1, 1);
            expired.RunUntil(3);
            Check(!Ready(expired, 1, 1) && !Ready(expired, 4, 1), "expired sends are missing, never valid zero");
            records.Add(new { Kind = "Expired", Final = expired.CaptureProtocolSnapshot(), Audit = expired.ReadAudit() });

            // Intentionally interleave epochs: latest-only v2 drops the delayed older source.
            var concurrent = Create();
            Schedule(concurrent, 0, 128, 1, 1, 8);
            Schedule(concurrent, 0, 0, 2, 2, 9);
            Schedule(concurrent, 2, 128, 1, 3, 8);
            Schedule(concurrent, 2, 0, 2, 4, 9);
            concurrent.RunUntil(7);
            Check(!Ready(concurrent, 1, 1) && !Ready(concurrent, 4, 1), "counterexample: interleaved correlation 1 lost");
            Check(Ready(concurrent, 1, 2) && Ready(concurrent, 4, 2), "counterexample: correlation 2 completes");
            records.Add(new { Kind = "ConcurrencyCounterexample", Final = concurrent.CaptureProtocolSnapshot(), Audit = concurrent.ReadAudit() });

            // The installed legacy transaction descriptor has one target, even with four members.
            byte[] descriptor = [1, 4, 0, 1, 2, 4, 1, 0];
            var candidate = Witness(false);
            var tx = Experiment006CircuitFixture.Create(Experiment006CircuitFixture.Author(candidate, descriptor));
            tx.Core.InstallProgram(4, new BytecodeAssembler().Assemble("HALT"), true, "Private transaction limitation fixture");
            tx.Core.Freeze();
            tx.Environment.SetCircuitTraining(Experiment006CircuitFixture.Training());
            Experiment006CircuitFixture.Activate(tx, 0, 1);
            Experiment006CircuitFixture.Activate(tx, 1, 2);
            var attempt = tx.ReadCircuitAudit().Single();
            Check(attempt.Committed, "legacy transaction valid execution may publish despite missing output");
            Check(tx.CaptureSnapshot().Neurons.Single(n => n.Id == 4).Program == "0D", "legacy publication changes only one program target");
            records.Add(new { Kind = "SingleTargetTransactionCounterexample", Attempt = attempt, Final = tx.CaptureProtocolSnapshot() });

            Check(2 * candidate.Length > 255, "two unchanged frames exceed one STAGE byte-length capacity");
            var report = new
            {
                Version = "007-feasibility-v1", Kind = "EngineeringOnly", Checks = checks,
                Representation = "REPRESENTABLE_UNCHANGED", JointSynthesis = "NOT_RUN",
                FrameBytes = candidate.Length, PhysicalRamBytes = 8 * 256,
                WitnessProgramHashes = new[] { Hash(Witness(false)), Hash(Witness(true)) },
                Witness = new { first.Correct, first.Instructions, first.Events }, Records = records,
                Limitations = new[] { "Latest-correlation-only transport", "Single program target per circuit transaction", "Single-output scoring and observations", "No atomic recruitment operation" }
            };
            if (evidencePath != null)
            {
                using (var file = File.Create(evidencePath))
                using (var gzip = new GZipStream(file, CompressionLevel.SmallestSize))
                    JsonSerializer.Serialize(gzip, report);
                process.Refresh();
                File.WriteAllText(evidencePath + ".resources.json", JsonSerializer.Serialize(new
                {
                    CpuMilliseconds = (process.TotalProcessorTime - cpu).TotalMilliseconds,
                    WallMilliseconds = timer.Elapsed.TotalMilliseconds,
                    PeakWorkingSetBytes = process.PeakWorkingSet64,
                    Scope = "Engineering witness, controls and fresh-VM replay only; not synthesis",
                    Instructions = first.Instructions, Events = first.Events
                }, new JsonSerializerOptions { WriteIndented = true }));
            }
            Console.WriteLine($"PASS 007 feasibility engineering: {checks.Count} assertions; witness {first.Correct}/20; synthesis NOT_RUN");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("FAIL 007 feasibility: " + ex); return 1; }
    }

    private static string Hash(byte[] code) => Convert.ToHexString(SHA256.HashData(code));

    private static byte[] Witness(bool carry)
    {
        var code = Experiment006SynthesisScaffold.Frame();
        // Independently authored private reference: existing grammar cells, no added opcodes.
        byte[] cells = carry
            ? [(byte)OpCode.Add, 0, 1, 0, (byte)OpCode.GreaterThan, 2, 0, 3, 0, 0, 0, 0]
            : [(byte)OpCode.Subtract, 0, 1, 0, (byte)OpCode.GreaterThan, 2, 0, 2, 0, 0, 0, 0];
        cells.CopyTo(code, Experiment006SynthesisScaffold.CellStart);
        new BytecodeVerifier().Verify(code);
        return code;
    }

    private static NeuralMachine Create(string mode = "baseline", bool duplicates = false)
    {
        var m = new NeuralMachine(Experiment006CircuitFixture.Options);
        var assembler = new BytecodeAssembler();
        var source = Experiment006SynthesisScaffold.Sensor;
        if (duplicates) source = source.Replace("SEND R0", "SEND R0\nSEND R0");
        foreach (var id in new[] { 0, 2 }) m.Core.InstallProgram(id, assembler.Assemble(source), true, "Host I/O predicate");
        m.Core.InstallProgram(1, mode == "neutral-sum" ? [(byte)OpCode.Halt] : Witness(mode == "swapped"), true, "Private host reference; no learner access");
        m.Core.InstallProgram(4, mode == "neutral-carry" ? [(byte)OpCode.Halt] : Witness(mode != "swapped"), true, "Private host reference; no learner access");
        foreach (var sensor in new[] { 0, 2 })
        foreach (var output in new[] { 1, 4 })
            if (!(sensor == 0 && ((mode == "route-sum" && output == 1) || (mode == "route-carry" && output == 4))))
                m.Core.Connect(sensor, output, 1);
        m.Core.Freeze();
        return m;
    }

    private static bool Ready(NeuralMachine m, int output, int correlation)
    {
        var ram = m.ReadMemory(output);
        return ram[1] == 1 && (ram[2] | ram[3] << 8) == correlation;
    }

    private static void Schedule(NeuralMachine m, int source, byte value, ushort correlation, long tick, long deadline)
    {
        if (!m.Environment.ScheduleV2(source, value, correlation, tick, deadline)) throw new InvalidOperationException("Input rejected");
    }

    private static (int Correct, long Instructions, long Events, string Evidence) Evaluate(string mode = "baseline", bool reverse = false, bool duplicates = false)
    {
        var m = Create(mode, duplicates);
        var records = new List<object>();
        var correct = 0;
        ushort correlation = 0;
        foreach (var inputs in new[] { new byte[] { 0, 128 }, new byte[] { 1, 127, 129, 255 } })
        foreach (var a in inputs)
        foreach (var b in inputs)
        {
            correlation++;
            var tick = m.CurrentTick;
            Schedule(m, reverse ? 2 : 0, reverse ? b : a, correlation, tick + 1, tick + 8);
            Schedule(m, reverse ? 0 : 2, reverse ? a : b, correlation, tick + 2, tick + 8);
            m.RunUntil(tick + 8);
            var sum = m.ReadMemory(1)[0]; var carry = m.ReadMemory(4)[0];
            var total = (a > 127 ? 1 : 0) + (b > 127 ? 1 : 0);
            var passed = Ready(m, 1, correlation) && Ready(m, 4, correlation) && sum == total % 2 && carry == total / 2 && m.GetStatistics().Faults == 0 && m.GetStatistics().PendingSpikes == 0;
            if (passed) correct++;
            records.Add(new { A = a, B = b, Correlation = correlation, Sum = sum, Carry = carry, SumReady = Ready(m, 1, correlation), CarryReady = Ready(m, 4, correlation), Correct = passed, Final = m.CaptureProtocolSnapshot() });
        }
        var stats = m.GetStatistics();
        return (correct, stats.ExecutedInstructions, stats.DeliveredSpikes,
            JsonSerializer.Serialize(new { Mode = mode, Reverse = reverse, Duplicates = duplicates, Cases = records, Audit = m.ReadAudit() }));
    }
}
