namespace Anam.Engine;
/// <summary>15 logical wire bytes: version, source, target, payload, kind, correlation16, deadline64.
/// IDs 0..254 are neurons; 255 is environment. Deadline is inclusive.</summary>
public readonly record struct SpikeEnvelopeV2(byte Version, byte Source, byte Target, byte Payload,
    SpikeKind Kind, ushort Correlation, long Deadline);
