namespace Anam.Engine;
/// <summary>One descriptor-specified edge update; zero conductance removes an edge.</summary>
internal readonly record struct CircuitLinkEdit(int Source, int Target, byte Strength);
