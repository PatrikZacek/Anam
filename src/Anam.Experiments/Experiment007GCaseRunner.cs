using Anam.Engine;
using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
namespace Anam.Experiments;

/// <summary>Bounded 007G execution and detached postrun evidence. No host candidate construction or retention.</summary>
public static class Experiment007GCaseRunner
{
    /// <summary>Runs one fixed case into a fresh directory. Failures preserve partial evidence and never become censored scientific failures.</summary>
    public static void Run(string variant,int seed,byte first,byte second,string output)
    {
        if(Directory.Exists(output)||File.Exists(output))throw new IOException("Refusing existing output path");
        Directory.CreateDirectory(output);
        if(first>15||second>15)throw new ArgumentOutOfRangeException(nameof(first));
        var process=Process.GetCurrentProcess();var cpu=process.TotalProcessorTime;var watch=Stopwatch.StartNew();var allocated=GC.GetTotalAllocatedBytes(true);
        var m=Experiment007GNetwork.Create(variant,seed);
        Experiment007GTraining.Set(m,(from a in new byte[]{0,128} from b in new byte[]{0,128} let row=(a>127?2:0)+(b>127?1:0)
            select new JointCircuitTrainingCase([new(0,a),new(2,b)],[(byte)(first>>row&1),(byte)(second>>row&1)])).ToArray());
        var s=new Experiment007GSession(m,variant);
        var phases=new List<object>();long peak=0;double last=0,maxInterval=0;long maxWork=0;
        string? failure=null;int held=0;long heldInstructions=0;
        try
        {
            while(m.ReadMemory(3)[134]==0)
            {
                process.Refresh();peak=Math.Max(peak,process.WorkingSet64);maxInterval=Math.Max(maxInterval,watch.Elapsed.TotalMilliseconds-last);last=watch.Elapsed.TotalMilliseconds;
                if(peak>512L*1024*1024)throw new InvalidOperationException("512 MiB sampled process ceiling");
                if(watch.Elapsed.TotalSeconds>45)throw new InvalidOperationException("45 second case ceiling");
                var before=m.ReadMemory(3);var work=m.GetStatistics().ExecutedInstructions;s.Step();work=m.GetStatistics().ExecutedInstructions-work;maxWork=Math.Max(maxWork,work);
                var after=m.ReadMemory(3);
                phases.Add(new{Activation=s.Activations,Before=Convert.ToHexString(before),After=Convert.ToHexString(after),Instructions=work,TrainingRevision=m.CircuitTrainingRevision});
            }
            (held,heldInstructions)=HeldOut(m,first,second);
        }
        catch(Exception ex){failure=ex.ToString();}
        var final=m.ReadMemory(3);var attempts=m.ReadCircuitAudit();var commits=attempts.Where(a=>a.Committed).ToArray();
        var solved=failure==null&&commits.Length==1&&commits[0].ExposedScore==4&&held==16&&m.GetStatistics().ProgramWrites==2;
        var evidence=new{Version="ANAM-007G-v1",Variant=variant,Seed=seed,First=first,Second=second,TrainingRevision=m.CircuitTrainingRevision,
            Phases=phases,Attempts=attempts,Audit=m.ReadAudit(),Publication=m.CapturePublicationSnapshot(),Final=Convert.ToHexString(final),
            Programs=new[]{Convert.ToHexString(m.ReadProgram(1)),Convert.ToHexString(m.ReadProgram(4))},HeldOut=held,HeldOutVmInstructions=heldInstructions,Failure=failure};
        var trace=Path.Combine(output,"trace.json.gz");
        using(var f=new FileStream(trace,FileMode.CreateNew))using(var z=new GZipStream(f,CompressionLevel.SmallestSize))JsonSerializer.Serialize(z,evidence);
        using var input=File.OpenRead(trace);var hash=Convert.ToHexString(SHA256.HashData(input));
        process.Refresh();peak=Math.Max(peak,process.WorkingSet64);maxInterval=Math.Max(maxInterval,watch.Elapsed.TotalMilliseconds-last);
        if(peak>512L*1024*1024||watch.Elapsed.TotalSeconds>45)failure??="Postrun serialization resource ceiling";
        int queries=final[193]+256*final[194];
        var result=new{Variant=variant,Seed=seed,First=first,Second=second,Solved=solved&&failure==null,Queries=queries,UnusedQueries=256-queries,
            Proposals=final[135]+256*final[136],Activations=s.Activations,VmInstructions=m.GetStatistics().ExecutedInstructions,TrialInstructions=attempts.Sum(a=>a.Instructions),
            TrialEvents=attempts.Sum(a=>a.Events),HostEvaluationRows=attempts.Sum(a=>a.Evaluations.Length),MaxActivationInstructions=maxWork,
            HeldOut=held,HeldOutVmInstructions=heldInstructions,Commits=commits.Length,Failure=failure,Censored=!solved&&failure==null,StopReason=failure!=null?"ENGINEERING_RESOURCE_FAILURE":solved?"SOLVED":variant=="P"?"PROBE_BLOCK_BOUNDARY":"QUERY_CEILING",
            CpuMilliseconds=(process.TotalProcessorTime-cpu).TotalMilliseconds,WallMilliseconds=watch.Elapsed.TotalMilliseconds,PeakWorkingSetBytes=peak,
            MaximumMemorySampleIntervalMilliseconds=maxInterval,MemorySampling="Each learner phase plus post-serialization; sampled guard, not OS hard limit",
            AllocatedBytes=GC.GetTotalAllocatedBytes(true)-allocated,TraceSha256=hash};
        File.WriteAllText(Path.Combine(output,"result.json"),JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
        if(failure!=null)throw new InvalidOperationException(failure);
    }
    private static (int Correct,long Instructions) HeldOut(NeuralMachine machine,byte first,byte second)
    {
        var fork=machine.CaptureCheckpoint().Restore();fork.ClearOutputObservations();var before=fork.GetStatistics().ExecutedInstructions;
        ushort correlation=0;int correct=0;
        foreach(byte a in new byte[]{1,127,129,255})foreach(byte b in new byte[]{1,127,129,255})
        {
            correlation++;var tick=fork.CurrentTick;
            if(!fork.BeginOutputObservation(correlation)||!fork.Environment.ScheduleV3(0,a,correlation,tick+1,tick+8)||!fork.Environment.ScheduleV3(2,b,correlation,tick+2,tick+8))
                throw new InvalidOperationException("Held-out capacity");
            fork.RunUntil(tick+9);int row=(a>127?2:0)+(b>127?1:0);
            if(JointOutputEvaluator.IsCorrect(fork.ReadOutputObservations(correlation),correlation,[1,4],[(byte)(first>>row&1),(byte)(second>>row&1)]))correct++;
        }
        return(correct,fork.GetStatistics().ExecutedInstructions-before);
    }
}
