using Anam.Engine;
namespace Anam.Experiments;
/// <summary>Compact complete-case summary; raw evidence is streamed separately.</summary>
public sealed record Experiment008BCaseResult(int Seed,string Mode,string Condition,int AcquisitionPositive,
    Experiment008BObservation[] Observations,Experiment008BMilestone[] Milestones,long Deliveries,long Instructions,long AuditRecords,
    MachineStatistics LiveStatistics,int ChangedCommits,int SynapseRequests,long ReferenceTransitions,int OracleChecks);
