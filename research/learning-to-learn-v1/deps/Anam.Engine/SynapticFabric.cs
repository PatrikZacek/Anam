namespace Anam.Engine;

/// <summary>Directed sparse graph representing the adaptive synaptic medium.</summary>
internal sealed class SynapticFabric
{
    private readonly List<Synapse>[] _outgoing;
    private readonly int[] _degrees;

    public int Count { get; private set; }

    public SynapticFabric(int neuronCount)
    {
        _outgoing = new List<Synapse>[neuronCount];
        _degrees = new int[neuronCount];
        for (var i = 0; i < neuronCount; i++)
        {
            _outgoing[i] = [];
        }
    }

    public IReadOnlyList<Synapse> Outgoing(int neuronId) => _outgoing[neuronId];

    public bool HasConnections(int neuronId) => _degrees[neuronId] > 0;

    public void Connect(int source, int target, float strength, long tick)
    {
        var outgoing = _outgoing[source];
        if (outgoing.Any(s => s.Target == target))
        {
            throw new InvalidOperationException($"Synapse {source} -> {target} already exists.");
        }

        outgoing.Add(new Synapse(source, target, strength, tick));
        _degrees[source]++;
        _degrees[target]++;
        Count++;
    }

    public bool Set(int source, int target, float strength, long tick)
    {
        var existing = _outgoing[source].Find(s => s.Target == target);
        if (existing != null)
        {
            _outgoing[source].Remove(existing);
            _degrees[source]--; _degrees[target]--; Count--;
        }
        if (strength > 0) Connect(source, target, strength, tick);
        return existing != null;
    }

    internal SynapticFabric DeepClone(int population, HashSet<int>? members = null)
    {
        var copy = new SynapticFabric(population);
        foreach (var s in _outgoing.SelectMany(x => x))
            if (members == null || members.Contains(s.Source) && members.Contains(s.Target))
                copy.Connect(s.Source, s.Target, s.StoredStrength, s.LastUpdatedTick);
        return copy;
    }

    public void Prune(long tick, float decayPerTick, float threshold)
    {
        foreach (var outgoing in _outgoing)
        {
            for (var i = outgoing.Count - 1; i >= 0; i--)
            {
                var synapse = outgoing[i];
                if (synapse.EffectiveStrength(tick, decayPerTick) >= threshold)
                {
                    continue;
                }

                _degrees[synapse.Source]--;
                _degrees[synapse.Target]--;
                outgoing.RemoveAt(i);
                Count--;
            }
        }
    }
}
