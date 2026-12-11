using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;
namespace Anam.Tests;

/// <summary>Behavior feedback isolation, bounded memory, VM fragment provenance and deterministic execution tests.</summary>
internal static class Experiment006ETests
{
    public static int RunAll()
    {
        try
        {
            ObservationTests();
            foreach (var strategy in new[] { "novelty", "reuse", "semantic" })
            {
                var machine = Experiment006ENetwork.Create(strategy, 12345, "no-feedback");
                var trace = new Experiment006ECaseRunner().Run(machine, "engineering", "no-feedback", strategy, 12345, 5, default);
                Check(trace.Evidence.Summary.Metrics.LiveFaults == 0, "no live VM faults: " + strategy);
                Check(trace.Evidence.Attempts.Length == 256, "exact bounded candidate evaluation count");
                Check(trace.Analysis.ArchivePeakEntries == 2, "bounded archive reaches capacity");
                Check(trace.Analysis.ProvenanceVerified, "child bytes follow recorded parent fragments");
                Check(trace.Evidence.Attempts.All(a => !a.Committed && a.ExposedScore == 0), "reward control preserves best program");
                foreach (var origin in trace.Origins)
                {
                    Check(origin.ConstructionInstructionOffsets.Length == 12, "twelve actual VM byte-write construction sites");
                    var ram = Convert.FromHexString(origin.AuthorRam);
                    Check(ram[205] <= 2 && ram[206] < 2, "bounded archive pointers");
                    if (ram[205] == 2)
                        Check(!ram.AsSpan(135, 8).SequenceEqual(ram.AsSpan(151, 8)), "distinct behaviors retained despite equal exposed fitness");
                }
                if (strategy != "novelty") Check(trace.Analysis.RecombinationAttempts > 0, "recombination exercised");
                var replay = new Experiment006ECaseRunner().Run(Experiment006ENetwork.Create(strategy, 12345, "no-feedback"),
                    "engineering", "no-feedback", strategy, 12345, 5, default);
                Check(JsonSerializer.Serialize(trace) == JsonSerializer.Serialize(replay), "exact engineering replay");
            }
            var noMemory = new Experiment006ECaseRunner().Run(Experiment006ENetwork.Create("semantic", 12345, "no-memory"),
                "engineering", "no-memory", "semantic", 12345, 5, default);
            Check(noMemory.Analysis.ArchivePeakEntries == 0 && noMemory.Analysis.RecombinationAttempts == 0, "memory ablation");
            Check(Experiment006EScaffold.Compile("systematic", 6006).SequenceEqual(Experiment006DScaffold.Compile("systematic", 6006)), "006D traversal byte identical");
            Console.WriteLine("PASS Experiment 006E: bounded observations, label isolation, two-entry semantic memory, VM recombination provenance, rollback and exact replay");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("FAIL Experiment 006E: " + ex); return 1; }
    }

    private static void ObservationTests()
    {
        NeuralMachine Fixture(byte label, int version = 1, int capacity = 4, bool feedback = true)
        {
            var m = Experiment006CircuitFixture.Create(Experiment006CircuitFixture.Author(Experiment006SynthesisScaffold.Frame()),
                new CircuitTrialLimits { ContractVersion = 3, BehaviorVersion = version, BehaviorAddress = 171,
                    BehaviorCapacity = capacity, FeedbackEnabled = feedback });
            m.Core.Freeze();
            m.Environment.SetCircuitTraining((from x in new byte[] { 0, 1 } from y in new byte[] { 0, 1 }
                select new CircuitTrainingCase([new(0, x), new(2, y)], label)).ToArray());
            Experiment006CircuitFixture.Activate(m, 0, 1);
            return m;
        }
        var a = Fixture(0); var b = Fixture(255);
        Check(a.ReadMemory(3).AsSpan(171, 12).SequenceEqual(b.ReadMemory(3).AsSpan(171, 12)), "observation independent of target labels");
        Check(a.ReadMemory(3)[171] == 1 && a.ReadMemory(3)[172] == 4, "versioned four-case response");
        Check(a.ReadCircuitAudit()[0].TrainingScore == 4 && b.ReadCircuitAudit()[0].TrainingScore == 0, "aggregate score separate from observation");
        var eval = a.ReadCircuitAudit()[0]; var ram = a.ReadMemory(3);
        for (var i = 0; i < 4; i++) Check(ram[173 + 2 * i] == eval.Evaluations[2 * i].Output && ram[174 + 2 * i] == 1, "actual executed outputs");
        Check(ram[181] + 256 * ram[182] == eval.Instructions, "exact charged trial cost");
        Check(Fixture(0, capacity: 3).ReadMemory(3).AsSpan(171, 10).ToArray().All(x => x == 0), "overflow fails closed");
        Check(Fixture(0, version: 0).ReadMemory(3).AsSpan(171, 12).ToArray().All(x => x == 0), "legacy opt-out unchanged");
        Check(Fixture(0, feedback: false).ReadMemory(3).AsSpan(171, 12).SequenceEqual(ram.AsSpan(171, 12)), "no reward preserves label-free observation");
        var bad = new NeuralMachine(Experiment006CircuitFixture.Options);
        try { bad.Core.ConfigureCircuitTrials(new CircuitTrialLimits { ContractVersion = 2, BehaviorVersion = 1 }); throw new Exception("unversioned observation accepted"); }
        catch (ArgumentOutOfRangeException) { }
        try { bad.Core.ConfigureCircuitTrials(new CircuitTrialLimits { ContractVersion = 3, BehaviorVersion = 1, BehaviorAddress = 250 }); throw new Exception("out of bounds response accepted"); }
        catch (ArgumentOutOfRangeException) { }
    }
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
