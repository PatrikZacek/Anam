namespace Anam.Engine;
/// <summary>Public training stimulus; no program bytes, task identity or sealed labels.</summary>
public sealed record CircuitTrainingInput(byte Target, byte Value);
