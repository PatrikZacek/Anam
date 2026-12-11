using Anam.Engine;
namespace Anam.Experiments;

/// <summary>One reproducible virtual-hardware probe, not a learning benchmark.</summary>
public sealed record Experiment004ACase(string Name, bool Passed, string Expectation, byte[] Outputs,
    MachineStatistics Statistics, int ActivatedNeurons, IReadOnlyList<MachineAuditEntry> Trace,
    MachineSnapshot Snapshot);
