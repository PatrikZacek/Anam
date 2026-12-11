namespace Anam.Engine;
/// <summary>Detached local code, persistent RAM and code-buffer state, encoded as hex.</summary>
public sealed record NeuronStateSnapshot(int Id,string Program,string Memory,string? Candidate,string? SavedProgram,bool Pinned,long LastActivityTick);
