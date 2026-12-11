namespace Anam.Engine;

/// <summary>A directed, use-dependent virtual connection that decays while idle.</summary>
internal sealed class Synapse
{
    public int Source { get; }
    public int Target { get; }
    public float StoredStrength { get; private set; }
    public long LastUpdatedTick { get; private set; }

    public Synapse(int source, int target, float initialStrength, long tick)
    {
        Source = source;
        Target = target;
        StoredStrength = initialStrength;
        LastUpdatedTick = tick;
    }

    public float EffectiveStrength(long tick, float decayPerTick) =>
        Math.Max(0f, StoredStrength - ((tick - LastUpdatedTick) * decayPerTick));

    public void Reinforce(long tick, float decayPerTick, float reinforcement)
    {
        StoredStrength = Math.Min(1f, EffectiveStrength(tick, decayPerTick) + reinforcement);
        LastUpdatedTick = tick;
    }
}
