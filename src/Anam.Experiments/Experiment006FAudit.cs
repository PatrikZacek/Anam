using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Detached, read-only composition and memory audit. Results never enter a learner.</summary>
public static class Experiment006FAudit
{
    /// <summary>Checks retained-parent provenance and reports all denominators, including duplicates and self-donation.</summary>
    public static object Measure(Experiment006ECaseTrace trace, bool indexed, bool fitnessDiversity, CancellationToken token)
    {
        var e = trace.Evidence;
        var attempts = e.Attempts.ToDictionary(a => a.Number);
        var seen = new HashSet<string>();
        var retained = new Dictionary<int, int>();
        var uses = new Dictionary<int, int>();
        var rows = new List<object>();
        var previous = new byte[256];
        var evictions = 0; var self = 0; var improves = 0; var novelRecombinations = 0;
        var genuine = new List<int>(); var parentVerified = true; var transitionsVerified = true;
        int[] Ids(byte[] ram) => Enumerable.Range(0, ram[205]).Select(i => ram[144 + i * 16] + 256 * ram[145 + i * 16]).ToArray();
        foreach (var o in trace.Origins)
        {
            token.ThrowIfCancellationRequested();
            var a = attempts[o.Candidate]; var ram = Convert.FromHexString(o.AuthorRam);
            var before = Ids(previous); var after = Ids(ram);
            var behavior = Experiment006DEvaluation.Behavior(a);
            var novel = a.ExecutionValid && seen.Add(behavior);
            var removed = before.Except(after).ToArray(); evictions += removed.Length;
            foreach (var id in after) retained.TryAdd(id, o.Candidate);
            foreach (var id in new[] { o.Parent, o.Donor }.Where(x => x > 0)) uses[id] = uses.GetValueOrDefault(id) + 1;
            var distinct = false;
            if (o.Method == "recombination")
            {
                if (o.Parent == o.Donor) self++;
                parentVerified &= before.Contains(o.Parent) && before.Contains(o.Donor);
                if (novel) novelRecombinations++;
                if (attempts.TryGetValue(o.Parent, out var p) && attempts.TryGetValue(o.Donor, out var d))
                {
                    distinct = o.Parent != o.Donor && p.ExecutionValid && d.ExecutionValid &&
                        behavior != Experiment006DEvaluation.Behavior(p) && behavior != Experiment006DEvaluation.Behavior(d);
                    if (a.ExecutionValid && a.TrainingScore > p.TrainingScore) improves++;
                    if (distinct && a.Committed && a.TrainingScore == 4 && e.Summary.Passed && trace.Analysis.ProvenanceVerified) genuine.Add(o.Candidate);
                }
            }
            if (indexed)
            {
                for (var slot=0;slot<7;slot++)
                {
                    var w=(e.Summary.Seed + o.Candidate*0x9e37 + slot*0x7f4b + 0xb529)&65535;
                    if(ram[164+slot] != (((w&255)+(w>>8))&255)%149) throw new InvalidOperationException("Counter-stream identity mismatch.");
                }
            }
            if (fitnessDiversity && before.Length == 2 && after.Contains(o.Candidate))
                transitionsVerified &= a.ExposedScore > before.Min(id => attempts[id].ExposedScore);
            rows.Add(new {
                o.Candidate, ArchiveBefore=before, ArchiveAfter=after, Evicted=removed,
                RetainedDistinctBehaviors=after.Select(id=>Experiment006DEvaluation.Behavior(attempts[id])).Distinct().Count(),
                EqualFitnessDistinctBehavior=after.Length==2 && attempts[after[0]].ExposedScore==attempts[after[1]].ExposedScore &&
                    Experiment006DEvaluation.Behavior(attempts[after[0]])!=Experiment006DEvaluation.Behavior(attempts[after[1]]),
                GlobalSemanticNovelty=novel, DifferentFromBothIndependentParents=distinct,
                StructuralNovelty=!e.Attempts.Take(o.Candidate-1).Any(p=>p.CandidateSha256==a.CandidateSha256),
                ReservedDraws=indexed?ram.AsSpan(164,7).ToArray():null
            });
            previous = ram;
        }
        var solution = e.Attempts.FirstOrDefault(a=>a.Committed && a.ExecutionValid && a.TrainingScore==4);
        var origin = solution==null?null:trace.Origins.Single(o=>o.Candidate==solution.Number);
        int? donorAblated=null;
        if (origin?.Method=="recombination")
        {
            // Remove the donated fragment by restoring the retained base parent's cell.
            var code=Convert.FromHexString(solution!.CandidateHex);
            var parent=Convert.FromHexString(attempts[origin.Parent].CandidateHex);
            Array.Copy(parent, Experiment006SynthesisScaffold.CellStart+4*origin.Cell, code, Experiment006SynthesisScaffold.CellStart+4*origin.Cell,4);
            donorAblated=Experiment006DEvaluation.Run(Experiment006DEvaluation.Replica(code),e.Summary.TaskMask,token).Count(r=>r.Correct);
        }
        if (!parentVerified || !transitionsVerified || !trace.Analysis.ProvenanceVerified ||
            e.Attempts.Any(a=>a.LiveBeforeTrialSha256!=a.LiveAfterTrialSha256) ||
            trace.Origins.Any(o=>o.ConstructionInstructionOffsets.Length!=12) ||
            e.Summary.Metrics.LiveFaults!=0 || !e.Summary.Metrics.PostFreezeCoreUntouched)
            throw new InvalidOperationException("006F engineering evidence gate failed.");
        return new { ParentRetentionVerified=parentVerified, RetentionTransitionsVerified=transitionsVerified,
            Evictions=evictions, SelfDonation=self, ImprovedRecombinationChildren=improves,
            GenuineCompositionCandidates=genuine, CorrectCompositionYield=trace.Analysis.RecombinationAttempts==0?(double?)null:(double)genuine.Count/trace.Analysis.RecombinationAttempts,
            NovelRecombinationYield=trace.Analysis.RecombinationAttempts==0?(double?)null:(double)novelRecombinations/trace.Analysis.RecombinationAttempts,
            ParentSelections=uses, SolutionOrigin=origin?.Method, EvaluationsToInstalledSolution=solution?.Number,
            DonorFragmentAblatedCorrect=donorAblated, ReservedDrawCount=indexed?7*trace.Origins.Length:0,
            ArchiveBytes=e.Summary.Strategy=="systematic" || e.Summary.Condition is "no-memory" or "aggregate-only"?0:32,
            CandidateArchiveTransitions=rows };
    }
}
