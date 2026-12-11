namespace Anam.Engine;
/// <summary>Internal owned immutable-by-convention program replacement; never shared with caller buffers.</summary>
internal sealed record CircuitProgramReplacement(int Target, byte[] Code);
