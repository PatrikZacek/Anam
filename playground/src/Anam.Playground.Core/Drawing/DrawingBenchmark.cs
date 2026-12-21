using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Anam.Playground.Drawing;

/// <summary>One timed run: compute time only, with the machine's own counters for the same span.</summary>
public sealed record BenchSample(string Kind, uint Seed, double Ms, long Events, long Instructions, long Ticks, int Attempts, int Matches);

public sealed record BenchStats(string Kind, int Count, double P50Ms, double P95Ms, double MeanMs, double MinMs, double MaxMs, double PerSecond,
    double EventsPerRun, double InstructionsPerRun, double TicksPerRun, double AttemptsPerRun);

public sealed record BenchMetadata(string Runtime, string Os, string Architecture, string Build, string Device, int Side, int Pixels,
    int Neurons, int Wires, uint Seed, bool Tracing, string Picture, int WarmupRedraws, int WarmupEpisodes, string Note);

public sealed record BenchReport(BenchMetadata Metadata, BenchStats? FirstExposure, BenchStats? Episodes, BenchStats? Redraws,
    IReadOnlyList<BenchSample> Samples);

/// <summary>
/// The opt-in drawing benchmark. It runs on its own unaudited machines and never touches a visitor's session.
/// Construction is excluded from every timing. An episode is a fresh machine shown the heart and rejected until
/// an automated whole-picture comparison finds every light right; that comparison is inside the episode's time.
/// A redraw is one Show of the heart to a machine that has already learned it.
/// </summary>
public sealed class DrawingBenchmark
{
    public const int WarmupRedraws = 40, MeasuredRedraws = 256, WarmupEpisodes = 4, MeasuredEpisodes = 24;
    public const uint FirstSeed = 173;

    private readonly int side;
    private readonly string picture;
    private readonly byte[] codes;
    private readonly string device;
    private DrawingNetwork? trained;
    private readonly List<BenchSample> samples = [];
    private int warmRedraws, warmEpisodes;

    public DrawingBenchmark(int side, string device)
    {
        if (side is not (8 or 16 or 32)) throw new PlaygroundRuleException("bad-size", "The board is 8, 16 or 32 pixels on a side.");
        this.side = side;
        this.device = string.IsNullOrWhiteSpace(device) ? "unspecified" : device.Length > 80 ? device[..80] : device;
        picture = DrawingProgram.Scale(DrawingProgram.Heart, side);
        codes = DrawingNetwork.EyeCodes(picture);
    }

    /// <summary>One fresh episode on a new machine with this seed. Warm-up episodes are run but not kept.</summary>
    public BenchSample Episode(uint seed, bool warmup)
    {
        var net = new DrawingNetwork(side, true, seed, audited: false);
        var before = net.Machine.GetStatistics();
        var clock = Stopwatch.StartNew();
        long ticks = net.Bare(codes, 0);
        int attempts = 1;
        int matches = DrawingNetwork.Matches(net.ReadBoard(), picture);
        var first = clock.Elapsed.TotalMilliseconds;
        long firstTicks = ticks;
        int firstMatches = matches;
        var afterFirst = net.Machine.GetStatistics();
        while (matches < net.Pixels)
        {
            if (attempts >= 8) throw new DrawingFaultException("An episode took more than eight attempts.");
            ticks += net.Bare(null, DrawingProgram.Wrong);
            attempts++;
            matches = DrawingNetwork.Matches(net.ReadBoard(), picture);
        }
        clock.Stop();
        var after = net.Machine.GetStatistics();
        var sample = new BenchSample("episode", seed, clock.Elapsed.TotalMilliseconds, after.DeliveredSpikes - before.DeliveredSpikes,
            after.ExecutedInstructions - before.ExecutedInstructions, ticks, attempts, matches);
        if (warmup) { warmEpisodes++; return sample; }
        samples.Add(new BenchSample("first-exposure", seed, first, afterFirst.DeliveredSpikes - before.DeliveredSpikes,
            afterFirst.ExecutedInstructions - before.ExecutedInstructions, firstTicks, 1, firstMatches));
        samples.Add(sample);
        return sample;
    }

    /// <summary>Redraws on a machine that learned the heart. The training itself is not timed.</summary>
    public IReadOnlyList<BenchSample> Redraws(int count, bool warmup)
    {
        if (count is < 1 or > MeasuredRedraws) throw new PlaygroundRuleException("bad-count", "Run 1 to 256 redraws at a time.");
        if (trained == null)
        {
            trained = new DrawingNetwork(side, true, FirstSeed, audited: false);
            trained.Bare(codes, 0);
            for (int k = 0; k < 8 && DrawingNetwork.Matches(trained.ReadBoard(), picture) < trained.Pixels; k++) trained.Bare(null, DrawingProgram.Wrong);
        }
        var list = new List<BenchSample>();
        for (int i = 0; i < count; i++)
        {
            var before = trained.Machine.GetStatistics();
            var clock = Stopwatch.StartNew();
            long ticks = trained.Bare(codes, 0);
            clock.Stop();
            var after = trained.Machine.GetStatistics();
            list.Add(new BenchSample("redraw", FirstSeed, clock.Elapsed.TotalMilliseconds, after.DeliveredSpikes - before.DeliveredSpikes,
                after.ExecutedInstructions - before.ExecutedInstructions, ticks, 1, -1));
        }
        int matches = DrawingNetwork.Matches(trained.ReadBoard(), picture);
        if (matches != trained.Pixels) throw new DrawingFaultException("A redraw did not reproduce the learned picture.");
        if (warmup) { warmRedraws += count; return list; }
        list = list.Select(s => s with { Matches = matches }).ToList();
        samples.AddRange(list);
        return list;
    }

    public BenchReport Report()
    {
        var p = side * side;
        var meta = new BenchMetadata(RuntimeInformation.FrameworkDescription, RuntimeInformation.OSDescription,
            RuntimeInformation.ProcessArchitecture.ToString(),
#if DEBUG
            "Debug",
#else
            "Release",
#endif
            device, side, p, 3 * p + 1, 4 * p, FirstSeed, false, "heart, scaled by nearest-neighbor replication",
            warmRedraws, warmEpisodes,
            "Compute time of Anam.Engine only: injection, delivery and the automated comparison. Rendering, replay, evidence capture and human delay are excluded.");
        return new BenchReport(meta, Stats("first-exposure"), Stats("episode"), Stats("redraw"), samples.ToArray());
    }

    private BenchStats? Stats(string kind)
    {
        var list = samples.Where(s => s.Kind == kind).ToList();
        if (list.Count == 0) return null;
        var ms = list.Select(s => s.Ms).Order().ToArray();
        double Pct(double q) => ms[Math.Min(ms.Length - 1, (int)Math.Ceiling(q * ms.Length) - 1)];
        double total = ms.Sum();
        return new BenchStats(kind, list.Count, Round(Pct(0.5)), Round(Pct(0.95)), Round(total / ms.Length), Round(ms[0]), Round(ms[^1]),
            Round(total > 0 ? list.Count * 1000 / total : 0),
            list.Average(s => (double)s.Events), list.Average(s => (double)s.Instructions), list.Average(s => (double)s.Ticks), list.Average(s => (double)s.Attempts));
    }

    private static double Round(double v) => Math.Round(v, 4);

    /// <summary>The full protocol for one repetition: warm-ups, then the measured runs. For native use.</summary>
    public static BenchReport RunAll(int side, string device, CancellationToken token)
    {
        var bench = new DrawingBenchmark(side, device);
        for (int i = 0; i < WarmupEpisodes; i++) { token.ThrowIfCancellationRequested(); bench.Episode(FirstSeed + (uint)i, warmup: true); }
        for (int i = 0; i < MeasuredEpisodes; i++) { token.ThrowIfCancellationRequested(); bench.Episode(FirstSeed + (uint)i, warmup: false); }
        token.ThrowIfCancellationRequested();
        bench.Redraws(WarmupRedraws, warmup: true);
        for (int i = 0; i < MeasuredRedraws; i += 32) { token.ThrowIfCancellationRequested(); bench.Redraws(32, warmup: false); }
        return bench.Report();
    }
}
