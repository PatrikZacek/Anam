namespace Anam.Engine;
/// <summary>Version-1 actual execution record. Missing values are distinguished by Ready; no expected label is present.</summary>
public sealed record OutputObservation(ushort Correlation, int Endpoint, byte Value, bool Ready, bool Completed, bool ExecutionValid);
