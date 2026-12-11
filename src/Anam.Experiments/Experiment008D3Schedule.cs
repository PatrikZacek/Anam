using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Anam.Experiments;

/// <summary>Private environmental generator/evaluator; distributions, seeds and phase labels never enter a learner.</summary>
public sealed class Experiment008D3Schedule(int index, bool development)
{
    /// <summary>Version-specific domain, disjoint from all historical development/confirmatory draws.</summary>
    public string Domain => "ANAM-008D-v3/" + (development ? "engineering/" : "confirmatory/") + index;
    /// <summary>First SHA-256 word, explicitly little-endian.</summary>
    public static uint Word(string text) => BinaryPrimitives.ReadUInt32LittleEndian(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    /// <summary>Registered history seed.</summary>
    public uint Seed => Word(Domain);
    /// <summary>Four fixed family groups, ten confirmatory histories each.</summary>
    public int Family => development ? index % 4 : index / 10;
    /// <summary>Strong or moderate majority probability, environment-only.</summary>
    public double Strength => Family < 2 ? .85 : .75;
    /// <summary>Offset in the fixed sixteen-round continuation/change phase.</summary>
    public int ChangeOffset => Family == 3 ? 4 : 0;
    /// <summary>Private actual majority direction for one physical association.</summary>
    public bool Majority(int round, int cell)
    {
        int context = cell / 2 + 1, cue = cell % 2, orientation = (int)(Seed & 1);
        bool majority = cue == (context == 1 ? orientation : 1 - orientation);
        return context == 2 && round >= 24 + ChangeOffset ? !majority : majority;
    }
    /// <summary>Private Bernoulli probability.</summary>
    public double Probability(int round, int cell) => Majority(round, cell) ? Strength : 1 - Strength;
    /// <summary>Training/evaluator PRF streams use different suffixes; no shared mutable RNG state.</summary>
    public bool Draw(string stream, int round, int cell, int sample = 0) => Word(Domain + "/" + stream + "/" + round + "/" + cell + "/" + sample) / 4294967296.0 < Probability(round, cell);
    /// <summary>Balanced four-cell ordering per round, independent of observed learner performance.</summary>
    public int[] Order(int round) => Family switch { 0 => [0, 1, 2, 3], 1 => [0, 2, 1, 3], _ => Enumerable.Range(0, 4).Select(i => (i + round + (int)(Seed % 4)) % 4).ToArray() };
    /// <summary>Observed outcome; development stress patterns are task-independent.</summary>
    public bool Outcome(int round, int cell)
    {
        if (!development) return Draw("training", round, cell);
        return index switch { 0 => true, 1 => false, 2 => (round + cell) % 2 == 0, 3 => round < 20, 4 => round % 8 < 4, 5 => Draw("stress-mixed", round, cell), 6 => (round + cell) % 3 != 0, 7 => true, 8 => round % 2 == 0, 9 => true, 10 => false, _ => Draw("stress-mixed", round, cell) };
    }
    /// <summary>Physical timing and events, excluding any target or correctness field.</summary>
    public Experiment008C2Event[] Events(long start, int round, int cell, bool outcome, bool shuffled)
    {
        int phase = (int)(Word(Domain + "/timing/" + round + "/" + cell) % 4), gap = Family >= 2 ? 7 : 3;
        long ct = start + 1 + phase, qt = ct + gap;
        int reveal = Family is 1 or 3 ? 7 : 4;
        var events = new List<Experiment008C2Event> { new(ct, 6, (byte)(cell / 2 + 1)), new(qt, cell % 2, 3) };
        if (outcome) events.Add(new(shuffled ? start + 32 + phase : qt + reveal, 2, 1));
        return events.OrderBy(e => e.Tick).ToArray();
    }
}

