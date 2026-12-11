namespace Anam.Experiments;
/// <summary>Complete circuit evidence plus VM-authored lineage and read-only semantic measurements.</summary>
public sealed record Experiment006ECaseTrace(Experiment006DCaseTrace Evidence, Experiment006EOrigin[] Origins, Experiment006EAnalysis Analysis, bool ExactReplayVerified = false);
