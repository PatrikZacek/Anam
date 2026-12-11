namespace Anam.Engine;
/// <summary>Version-1 multi-program staging counters and owned slot diagnostics.</summary>
public sealed record CircuitPublicationSnapshot(int Version, int StageOperations, CircuitStagingSnapshot[] Authors);
