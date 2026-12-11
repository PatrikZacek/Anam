namespace Anam.Engine;
/// <summary>V3 bounded source-group delivery. RAM scratch is cleared once before each complete group.</summary>
public sealed record CorrelationReceiverContract
{
    /// <summary>Only explicit version 3 is supported; v2 receivers are never changed.</summary>
    public int Version { get; init; } = 3;
    /// <summary>Receiving neuron.</summary>
    public int Target { get; init; }
    /// <summary>Canonical delivery order of distinct required sources; 255 identifies environment input.</summary>
    public byte[] Sources { get; init; } = [];
    /// <summary>Slots including completed tombstones, retained through their inclusive deadline.</summary>
    public int Capacity { get; init; } = 2;
    /// <summary>Start of per-message scratch RAM, explicitly reset before grouped delivery.</summary>
    public int ScratchAddress { get; init; }
    /// <summary>Size of per-message scratch RAM; default matches the existing source-pair frame.</summary>
    public int ScratchLength { get; init; } = 8;
    internal void Validate(SimulationOptions options)
    {
        if (Version != 3 || Target < 0 || Target >= options.NeuronCount || Capacity is < 2 or > 32 ||
            Sources.Length is < 1 or > 8 || Sources.Distinct().Count() != Sources.Length ||
            Sources.Any(s => s != 255 && s >= options.NeuronCount) || ScratchAddress < 0 || ScratchLength < 0 ||
            ScratchAddress + ScratchLength > options.MemoryBytes) throw new ArgumentException("Invalid v3 receiver contract.");
    }
}
