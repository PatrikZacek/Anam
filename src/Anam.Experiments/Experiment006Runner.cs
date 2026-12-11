using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Short deterministic public communication pilot; never generates candidate programs.</summary>
public sealed class Experiment006Runner
{
    /// <summary>Runs zero/nonzero pairs under order, duplicate, missing and deadline perturbations.</summary>
    public IReadOnlyList<Experiment006Case> Run(int seed = 6006, CancellationToken token = default)
    {
        var cases = new List<Experiment006Case>();
        var random = new Random(seed);
        foreach (var x in new byte[] { 0, 7 })
        foreach (var y in new byte[] { 0, 11 })
        foreach (var schedule in new[] { "ordered", "reversed", "latency", "duplicate", "missing-left", "missing-right", "expired" })
        {
            token.ThrowIfCancellationRequested();
            var m = Experiment006Fixture.Create(schedule == "duplicate");
            var initial = m.CaptureProtocolSnapshot();
            var leftTick = schedule == "latency" ? random.Next(1, 7) : 1;
            var rightTick = schedule == "latency" ? random.Next(1, 7) : 1;
            var deadline = 10;
            if (schedule == "expired") rightTick = deadline;
            void Input(int target, byte value, int tick)
            {
                if (!m.Environment.ScheduleV2(target, value, 1, tick, deadline))
                    throw new InvalidOperationException("Fixture input rejected");
            }
            if (schedule == "reversed") { Input(2, y, rightTick); Input(0, x, leftTick); }
            else
            {
                if (schedule != "missing-left") Input(0, x, leftTick);
                if (schedule != "missing-right") Input(2, y, rightTick);
                if (schedule == "duplicate") { Input(0, x, leftTick); Input(2, y, rightTick); }
            }
            m.RunUntil(12, token);
            var ram = m.ReadMemory(1);
            var ready = schedule is not ("missing-left" or "missing-right" or "expired");
            var passed = (ram[1] == 1) == ready && (!ready || ram[0] == 3 * x + y) && m.GetStatistics().Faults == 0;
            cases.Add(new(schedule, x, y, ready, passed, ram, initial, m.CaptureProtocolSnapshot(), m.ReadAudit().ToArray()));
        }
        return cases;
    }
}
