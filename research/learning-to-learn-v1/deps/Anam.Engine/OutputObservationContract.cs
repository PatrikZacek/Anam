namespace Anam.Engine;
/// <summary>Bounded, explicitly ordered endpoint mapping for RAM[0..3] output records.</summary>
public sealed record OutputObservationContract
{
    /// <summary>Only version 1 is supported.</summary>
    public int Version { get; init; } = 1;
    /// <summary>Ordered distinct endpoint IDs; no function names are interpreted by the engine.</summary>
    public int[] Endpoints { get; init; } = [];
    /// <summary>Maximum retained correlations, including completed records, until explicit clearing.</summary>
    public int Capacity { get; init; } = 4;
    internal void Validate(int population)
    {
        if (Version != 1 || Capacity is < 1 or > 32 || Endpoints.Length is < 1 or > 8 ||
            Endpoints.Distinct().Count() != Endpoints.Length || Endpoints.Any(i => i < 0 || i >= population))
            throw new ArgumentException("Invalid output observation contract.");
    }
}
