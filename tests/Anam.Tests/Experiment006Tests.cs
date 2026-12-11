using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;
namespace Anam.Tests;

/// <summary>Protocol acceptance and negative tests, separate from research implementation.</summary>
internal static class Experiment006Tests
{
    public static int RunAll()
    {
        try
        {
            var runner = new Experiment006Runner();
            var cases = runner.Run();
            Check(cases.Count == 28 && cases.All(c => c.Passed), "28 communication cases");
            Check(JsonSerializer.Serialize(cases) == JsonSerializer.Serialize(runner.Run()), "complete deterministic replay");
            Check(cases.Where(c => c.Schedule == "duplicate").All(c => c.Trace.Count(e => e.Operation == "envelope-v2" && !e.Success) == 4), "environment and wire duplicates rejected");
            Check(cases.Where(c => c.Schedule == "expired").All(c => c.Trace.Any(e => e.Operation == "envelope-v2" && !e.Success)), "expired wire rejected");
            Epochs(); Invalid(); Bounds(); Addressing(); Legacy();
            Console.WriteLine("PASS Experiment 006A: 28 scenarios, exact replay, correlation rollover refusal, resynchronization, malformed inputs, queue/event caps and legacy zero suppression");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("FAIL Experiment 006A: " + ex); return 1; }
    }

    private static void Epochs()
    {
        var m = Experiment006Fixture.Create();
        Check(m.Environment.ScheduleV2(0, 7, 255, 1, 5), "incomplete old epoch");
        m.RunUntil(6);
        Check(m.ReadMemory(1)[1] == 0, "missing pair has no output");
        Check(m.Environment.ScheduleV2(2, 11, 256, 7, 12), "high correlation byte");
        Check(m.Environment.ScheduleV2(0, 0, 256, 8, 12), "new left");
        m.RunUntil(10);
        Check(m.ReadMemory(1)[0] == 11 && m.ReadMemory(1)[1] == 1 && m.ReadMemory(1)[3] == 1, "no cross-epoch pairing");
        var ram = m.ReadMemory(1);
        Check(m.Environment.ScheduleV2(0, 99, 255, 11, 12), "old scheduled for rejection");
        m.RunUntil(12);
        Check(ram.SequenceEqual(m.ReadMemory(1)), "old epoch rejected without RAM mutation");
        Check(m.Environment.ScheduleV2(0, 1, 65535, 13, 20), "last epoch");
        m.RunUntil(15);
        Check(m.Environment.ScheduleV2(0, 2, 1, 16, 20), "wrapped epoch queued");
        m.RunUntil(20);
        Check(m.CaptureProtocolSnapshot().Inboxes.Single(i => i.Target == 0).Correlation == 65535, "wrap cannot be accepted");
    }

    private static void Invalid()
    {
        var m = Experiment006Fixture.Create();
        var before = JsonSerializer.Serialize(m.CaptureProtocolSnapshot());
        Check(!m.Environment.ScheduleV2(255, 0, 1, 1, 3), "unaddressable target");
        Check(!m.Environment.ScheduleV2(-1, 0, 1, 1, 3), "negative target");
        Check(!m.Environment.ScheduleV2(0, 0, 0, 1, 3), "zero correlator");
        Check(!m.Environment.ScheduleV2(0, 0, 1, 0, 3), "past input");
        Check(!m.Environment.ScheduleV2(0, 0, 1, 4, 3), "expired input");
        Check(!m.Environment.ScheduleV2(0, 0, 1, 1, 1025), "oversized lifetime");
        Check(!m.Environment.ScheduleV2(0, 0, 1, 1, 3, (SpikeKind)9), "malformed kind");
        Check(!m.Environment.ScheduleV2(0, 2, 1, 1, 3, SpikeKind.Feedback), "feedback is one bit");
        Check(before == JsonSerializer.Serialize(m.CaptureProtocolSnapshot()), "malformed input has no machine mutation");
        Check(m.Environment.ScheduleV2(0, 7, 1, 1, 5), "left");
        Check(m.Environment.ScheduleV2(2, 11, 1, 1, 6), "conflicting deadline");
        m.RunUntil(7);
        Check(m.ReadMemory(1)[1] == 0 && m.ReadMemory(254).All(b => b == 0), "deadline conflict rejected, unrelated neuron untouched");
        try { _ = new NeuralMachine(new SimulationOptions { SpikeProtocolV2 = true }); throw new Exception("population not capped"); }
        catch (ArgumentOutOfRangeException) { }
        try { new BytecodeVerifier().Verify([(byte)OpCode.ReadCorrelation, 0]); throw new Exception("truncation accepted"); }
        catch (FormatException) { }
        try { new BytecodeVerifier().Verify([(byte)OpCode.ReadSource, 8]); throw new Exception("invalid register accepted"); }
        catch (FormatException) { }
    }

    private static void Bounds()
    {
        var m = new NeuralMachine(new SimulationOptions { NeuronCount = 3, SpikeProtocolV2 = true, MaximumPendingEvents = 1, MaximumEventsPerRun = 1 });
        Check(m.Environment.ScheduleV2(0, 0, 1, 1, 2), "first queued");
        Check(!m.Environment.ScheduleV2(1, 0, 1, 1, 2), "queue bounded");
        m.RunUntil(2);
        var busy = new NeuralMachine(new SimulationOptions { NeuronCount = 3, SpikeProtocolV2 = true, MaximumEventsPerRun = 1 });
        busy.Environment.ScheduleV2(0, 0, 1, 1, 2); busy.Environment.ScheduleV2(1, 0, 1, 1, 2);
        try { busy.RunUntil(2); throw new Exception("event limit missing"); } catch (InvalidOperationException) { }
        Check(busy.GetStatistics().PendingSpikes == 1, "budget preserves unprocessed event");
    }

    private static void Addressing()
    {
        var m = new NeuralMachine(new SimulationOptions { NeuronCount = 255, SpikeProtocolV2 = true, DecayPerTick = 0 });
        var a = new BytecodeAssembler();
        m.Core.InstallProgram(254, a.Assemble("READ R0\nSEND R0\nHALT"), true);
        m.Core.InstallProgram(253, a.Assemble("SOURCE R0\nSTR 0 R0\nREAD R1\nSTR 1 R1\nHALT"), true);
        m.Core.Connect(254, 253, 0.5f); m.Core.Freeze();
        Check(m.Environment.ScheduleV2(254, 7, 1, 1, 4), "highest address reachable");
        m.RunUntil(4);
        Check(m.ReadMemory(253)[0] == 254 && m.ReadMemory(253)[1] == 7, "source identity and digital bytes survive fractional-strength link");
        using var cancel = new CancellationTokenSource(); cancel.Cancel();
        var snapshot = JsonSerializer.Serialize(m.CaptureProtocolSnapshot());
        try { m.RunUntil(5, cancel.Token); throw new Exception("cancellation ignored"); }
        catch (OperationCanceledException) { }
        Check(snapshot == JsonSerializer.Serialize(m.CaptureProtocolSnapshot()), "cancellation precedes mutation");
    }

    private static void Legacy()
    {
        var m = new NeuralMachine(new SimulationOptions { NeuronCount = 3 });
        m.Core.InstallProgram(0, new BytecodeAssembler().Assemble("READ R0\nSEND R0\nHALT"), true);
        m.Core.Connect(0, 1, 1); m.Core.Freeze();
        m.Environment.Stimulate(0, 0); m.RunUntil(3);
        Check(m.GetStatistics().TransmittedSpikes == 0, "legacy SEND still suppresses zero");
    }
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
