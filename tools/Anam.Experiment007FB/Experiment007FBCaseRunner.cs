using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Bounded CPU-only scheduler and read-only streaming audit recorder.</summary>
public static class Experiment007FBCaseRunner
{
    /// <summary>Runs one isolated case. Labels enter only the existing private evaluator.</summary>
    public static object Run(Experiment007EPolicy policy,int seed,byte first,byte second,string path,bool revised)
    {
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var process=Process.GetCurrentProcess();var cpu=process.TotalProcessorTime;var watch=Stopwatch.StartNew();
        const string condition="full";
        var machine=revised?Experiment007FANetwork.Create(policy,seed):Experiment007ENetwork.Create(policy,seed);
        try {
        Experiment007DEvaluator.SetTraining(machine,first,second);
        var episodes=new List<object>();var replacements=0;var recombinations=0;var mutations=0;var maxOccupancy=0;
        for(var i=0;i<256 && machine.ReadMemory(3)[134]==0;i++)
        {
            timeout.Token.ThrowIfCancellationRequested();
            process.Refresh();if(process.WorkingSet64>512L*1024*1024)throw new InvalidOperationException("RESOURCE_BLOCKED: 512 MiB sampled working set");
            var before=machine.ReadMemory(3);Experiment007DRunner.Run(machine,1,timeout.Token);var after=machine.ReadMemory(3);
            int Identity(int slot)=>slot==0?before[186]+256*before[187]:before[247]+256*before[248];
            var parent=after[152]==0?0:Identity(after[153]);var donor=after[152]==3?Identity(after[154]):0;
            if(after[152]==3)recombinations++;if(after[152] is 1 or 2)mutations++;
            if(!before.AsSpan(171,29).SequenceEqual(after.AsSpan(171,29))||!before.AsSpan(244,5).SequenceEqual(after.AsSpan(244,5)))replacements++;
            maxOccupancy=Math.Max(maxOccupancy,after[156]);
            episodes.Add(new{Candidate=i+1,Before=Convert.ToHexString(before),After=Convert.ToHexString(after),Operator=policy==Experiment007EPolicy.Systematic?-1:after[152],Parent=parent,Donor=donor,SourceCell=after[155],DestinationCell=after[155],ChargedInstructions=machine.GetStatistics().ExecutedInstructions});
        }
        Experiment007EValidation.Verify(machine);
        var held=Experiment007DEvaluator.HeldOut(machine,first,second);var state=machine.ReadMemory(3);var attempts=machine.ReadCircuitAudit();
        var solved=state[137]==4&&held==16;
        var ablations=solved?Experiment007EInstalledAblation.Run(machine,first,second):[];
        if(solved&&ablations.Any(x=>x==16))throw new InvalidOperationException("Installed circuit causal ablation failed");
        var evidence=new{Generator=revised?"Revised":"Original",Policy=policy.ToString(),Seed=seed,Condition=condition,First=first,Second=second,Episodes=episodes,HeldOut=held,Ablations=ablations,
            Programs=new[]{Convert.ToHexString(machine.ReadProgram(1)),Convert.ToHexString(machine.ReadProgram(4))},Final=machine.CaptureCommunicationSnapshot(),Publication=machine.CapturePublicationSnapshot(),Attempts=attempts,Audit=machine.ReadAudit()};
        using(var file=new FileStream(path,FileMode.CreateNew))using(var gzip=new GZipStream(file,CompressionLevel.SmallestSize))JsonSerializer.Serialize(gzip,evidence);
        var hash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
        var structures=attempts.Select(a=>string.Join("/",a.Programs!.Select(p=>p.Sha256))).ToArray();
        var behaviors=attempts.Where(a=>a.ExecutionValid).Select(a=>JsonSerializer.Serialize(a.Evaluations.Where((_,i)=>i%2==0).Select(e=>e.Outputs!.Select(o=>new{o.Value,o.Ready})))).ToArray();
        process.Refresh();
        return new{Generator=revised?"Revised":"Original",Policy=policy.ToString(),Seed=seed,Condition=condition,First=first,Second=second,Solved=solved,Evaluations=state[135]+256*state[136],Censored=!solved,
            BestScore=state[137],HeldOut=held,ChargedInstructions=machine.GetStatistics().ExecutedInstructions,TrialInstructions=attempts.Sum(a=>a.Instructions),
            Invalid=attempts.Count(a=>!a.ExecutionValid)+(state[135]+256*state[136]-attempts.Count),StagingRejected=state[135]+256*state[136]-attempts.Count,Duplicates=structures.Length-structures.Distinct().Count(),UniquePairs=structures.Distinct().Count(),UniqueBehaviors=behaviors.Distinct().Count(),
            Mutations=mutations,Recombinations=recombinations,ArchiveOccupancy=maxOccupancy,ArchiveUpdates=replacements,Commits=attempts.Count(a=>a.Committed),
            TraceSha256=hash,CpuMilliseconds=(process.TotalProcessorTime-cpu).TotalMilliseconds,WallMilliseconds=watch.Elapsed.TotalMilliseconds,PeakWorkingSetBytes=process.PeakWorkingSet64};
        } catch(Exception ex) {
            using var file=new FileStream(path+".failure.gz",FileMode.CreateNew);
            using var gzip=new GZipStream(file,CompressionLevel.SmallestSize);
            JsonSerializer.Serialize(gzip,new{Generator=revised?"Revised":"Original",Policy=policy.ToString(),Seed=seed,First=first,Second=second,Error=ex.ToString(),RAM=Convert.ToHexString(machine.ReadMemory(3)),Statistics=machine.GetStatistics(),Attempts=machine.ReadCircuitAudit(),Audit=machine.ReadAudit(),Publication=machine.CapturePublicationSnapshot()});
            throw;
        }
    }
}


