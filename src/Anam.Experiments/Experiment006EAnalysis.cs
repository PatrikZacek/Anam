using Anam.Engine;
namespace Anam.Experiments;
/// <summary>Read-only post-run analysis, never fed back to candidate construction.</summary>
public sealed record Experiment006EAnalysis(int Executable, int UniqueExecutableBytecode, int SemanticDuplicates,
    double NovelBehaviorsPer100Evaluations, int RecombinationAttempts, int ExecutableRecombinations,
    int NovelRecombinations, int DifferentFromBothParents, double? CompositionSuccessRate,
    int[] ImprovementEvaluations, int? EvaluationsToSolution, long? VmInstructionsToSolution,
    bool ProvenanceVerified, int ArchiveCapacity, int ArchiveBytes, int ArchivePeakEntries, int LearnerCodeBytes)
{
    /// <summary>Checks fragment lineage against actual prior candidates and measures global behavioral novelty.</summary>
    public static Experiment006EAnalysis Measure(Experiment006DCaseTrace trace, IReadOnlyList<Experiment006EOrigin> origins)
    {
        var seen = new HashSet<string>(); var valid=0; var recombinations=0; var executableRecombinations=0;
        var novelRecombinations=0; var different=0; var verified=true; byte best=0;
        var improvements=new List<int>(); var byId=trace.Attempts.ToDictionary(a=>a.Number);
        foreach(var origin in origins)
        {
            var attempt=byId[origin.Candidate]; var behavior=Experiment006DEvaluation.Behavior(attempt);
            var novel=attempt.ExecutionValid && seen.Add(behavior); if(attempt.ExecutionValid)valid++;
            if(attempt.ExecutionValid && attempt.TrainingScore>best) { best=attempt.TrainingScore; improvements.Add(attempt.Number); }
            if(origin.Method=="recombination")
            {
                recombinations++; if(attempt.ExecutionValid) executableRecombinations++; if(novel) novelRecombinations++;
                if(!byId.TryGetValue(origin.Parent,out var parent) || !byId.TryGetValue(origin.Donor,out var donor) ||
                    origin.Parent>=origin.Candidate || origin.Donor>=origin.Candidate || origin.Cell is <0 or >2)
                    {verified=false;continue;}
                var expected=Convert.FromHexString(parent.CandidateHex); var source=Convert.FromHexString(donor.CandidateHex);
                var offset=Experiment006SynthesisScaffold.CellStart+4*origin.Cell;
                Array.Copy(source,offset,expected,offset,4);
                verified &= Convert.ToHexString(expected)==attempt.CandidateHex && parent.ExecutionValid && donor.ExecutionValid;
                if(attempt.ExecutionValid && behavior!=Experiment006DEvaluation.Behavior(parent) && behavior!=Experiment006DEvaluation.Behavior(donor))different++;
            }
        }
        var solution=trace.Attempts.FirstOrDefault(a=>a.ExecutionValid && a.TrainingScore==4);
        var peak=origins.Select(o=>Convert.FromHexString(o.AuthorRam)[205]).DefaultIfEmpty((byte)0).Max();
        var semantic=trace.Summary.Strategy!="systematic";
        return new(valid,trace.Attempts.Where(a=>a.ExecutionValid).Select(a=>a.CandidateSha256).Distinct().Count(), valid-seen.Count,
            origins.Count==0?0:100.0*seen.Count/origins.Count,recombinations,executableRecombinations,novelRecombinations,different,
            recombinations==0?null:(double)novelRecombinations/recombinations, improvements.ToArray(),solution?.Number,
            solution==null?null:trace.Episodes.Where(e=>e.CandidateNumber<=solution.Number).Sum(e=>e.VmInstructions), verified,
            semantic?2:0,semantic?32:0,peak,Convert.FromHexString(trace.Initial.Machine.Neurons.Single(n=>n.Id==3).Program).Length);
    }
}
