using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Anam.Engine;
namespace Anam.Experiments;

/// <summary>CPU-only bounded C2 scheduler and diagnostic recorder; cannot construct or rank candidates.</summary>
public static class Experiment007FC2CaseRunner
{
    /// <summary>Runs a fresh case using evaluator-private labels and saves immutable complete provenance.</summary>
    public static object Run(string config,Experiment007EPolicy policy,int seed,byte first,byte second,string path,string ablation="full")
    {
        if (!new[]{"A","B","C","D"}.Contains(config))throw new ArgumentException("Configuration");
        var process=Process.GetCurrentProcess(); var cpu=process.TotalProcessorTime; var allocated=GC.GetTotalAllocatedBytes(true);var watch=Stopwatch.StartNew();
        var condition=ablation=="no-recombination"?ablation:"full";
        var m=Experiment007FC2Network.Create(policy,seed,condition,feedbackEnabled:ablation!="no-reward",editingEnabled:ablation!="no-code",endpointRetention:config!="A");
        var session=new Experiment007FC2Session(m,config=="C"?GlialMode.Active:config=="D"?GlialMode.Sham:GlialMode.EndpointOnly,ablation);
        Experiment007DEvaluator.SetTraining(m,first,second);
        var episodes=new List<object>();
        try
        {
            for(int i=0;i<256&&m.ReadMemory(3)[134]==0;i++)
            {
                if(watch.Elapsed.TotalSeconds>45)throw new InvalidOperationException("45 second case limit");
                process.Refresh();if(process.WorkingSet64>512L*1024*1024)throw new InvalidOperationException("512 MiB case memory limit");
                var tick=m.CurrentTick; var before=m.ReadMemory(3);var instructions=m.GetStatistics().ExecutedInstructions;
                session.Step();var after=m.ReadMemory(3);
                var work=m.GetStatistics().ExecutedInstructions-instructions;
                if(work>16384)throw new InvalidOperationException("Two-activation complete-attempt guard");
                episodes.Add(new{Candidate=i+1,Tick=tick,Before=Convert.ToHexString(before),After=Convert.ToHexString(after),VmInstructions=work,GlialUpdates=session.RegulatoryUpdates});
            }
            if(ablation!="no-code") Experiment007EValidation.Verify(m);
            else if(m.GetStatistics().ProgramWrites!=0)throw new InvalidOperationException("Disabled code modification published");
            var state=m.ReadMemory(3);var attempts=m.ReadCircuitAudit();
            var held=Experiment007DEvaluator.HeldOut(m,first,second);var solved=state[137]==4&&held==16;
            var ablations=solved?Experiment007EInstalledAblation.Run(m,first,second):[];
            var evidence=new{Version="007FC2-v1",Configuration=config,Policy=policy.ToString(),Seed=seed,First=first,Second=second,Ablation=ablation,
                Episodes=episodes,Attempts=attempts,Audit=m.ReadAudit(),Glial=session.ReadAudit(),Final=m.CaptureCommunicationSnapshot(),Publication=m.CapturePublicationSnapshot(),
                Programs=new[]{Convert.ToHexString(m.ReadProgram(1)),Convert.ToHexString(m.ReadProgram(4))},HeldOut=held,InstalledAblations=ablations};
            using(var file=new FileStream(path,FileMode.CreateNew))using(var gzip=new GZipStream(file,CompressionLevel.SmallestSize))JsonSerializer.Serialize(gzip,evidence);
            using var hashStream=File.OpenRead(path);var hash=Convert.ToHexString(SHA256.HashData(hashStream));
            var structures=attempts.Select(a=>string.Join("/",a.Programs!.Select(p=>p.Sha256))).ToArray();
            var behaviors=attempts.Where(a=>a.ExecutionValid).Select(a=>JsonSerializer.Serialize(a.Evaluations.Where((_,i)=>i%2==0).Select(e=>e.Outputs!.Select(o=>new{o.Value,o.Ready})))).ToArray();
            process.Refresh();
            return new{Configuration=config,Policy=policy.ToString(),Seed=seed,First=first,Second=second,Ablation=ablation,Solved=solved,Evaluations=state[135]+256*state[136],Censored=!solved,
                BestScore=state[137],HeldOut=held,VmInstructions=m.GetStatistics().ExecutedInstructions,TrialInstructions=attempts.Sum(a=>a.Instructions),GlialUpdates=session.RegulatoryUpdates,
                Invalid=attempts.Count(a=>!a.ExecutionValid)+(state[135]+256*state[136]-attempts.Count),Duplicates=structures.Length-structures.Distinct().Count(),
                UniquePairs=structures.Distinct().Count(),UniqueBehaviors=behaviors.Distinct().Count(),Commits=attempts.Count(a=>a.Committed),
                TraceSha256=hash,CpuMilliseconds=(process.TotalProcessorTime-cpu).TotalMilliseconds,WallMilliseconds=watch.Elapsed.TotalMilliseconds,
                ClrAllocatedBytes=GC.GetTotalAllocatedBytes(true)-allocated,PeakWorkingSetBytes=process.PeakWorkingSet64};
        }
        catch(Exception ex)
        {
            using var file=new FileStream(path+".failure.gz",FileMode.CreateNew);using var gzip=new GZipStream(file,CompressionLevel.SmallestSize);
            JsonSerializer.Serialize(gzip,new{Error=ex.ToString(),Episodes=episodes,Statistics=m.GetStatistics(),Attempts=m.ReadCircuitAudit(),Glial=session.ReadAudit(),Audit=m.ReadAudit()});throw;
        }
    }
}
