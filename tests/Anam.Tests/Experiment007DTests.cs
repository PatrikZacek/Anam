using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;

namespace Anam.Tests;

/// <summary>Engineering validation of a VM-native joint policy, separate from confirmatory scientific synthesis.</summary>
internal static class Experiment007DTests
{
    private static readonly List<string> Checks = [];
    private static void Check(bool value,string name)
    {
        if(!value)throw new InvalidOperationException(name);
        Checks.Add(name);
    }
    private static string Json<T>(T value)=>JsonSerializer.Serialize(value);
    private static string Hash(byte[] value)=>Convert.ToHexString(SHA256.HashData(value));

    public static int RunAll(string? evidencePath=null)
    {
        try
        {
            Checks.Clear();var process=Process.GetCurrentProcess();var cpu=process.TotalProcessorTime;
            var allocation=GC.GetTotalAllocatedBytes(true);var watch=Stopwatch.StartNew();
            var m=Experiment007DNetwork.Create();
            Check(m.Core.IsFrozen&&m.ReadProgram(1).SequenceEqual(new byte[]{(byte)OpCode.Halt})&&m.ReadProgram(4).SequenceEqual(new byte[]{(byte)OpCode.Halt}),"Frozen Core and both endpoints initially neutral");
            var policy=m.ReadProgram(3);Experiment007DEvaluator.SetTraining(m,6,8);
            var state=Experiment007DRunner.Run(m);
            Check(state.Done&&state.BestScore==4&&state.Attempts<=256,"VM joint learner reaches 4/4 training within declared grammar budget: "+Json(state));
            Check(m.ReadProgram(3).SequenceEqual(policy),"Learner policy unchanged after freeze");
            Check(policy.AsSpan().IndexOf(m.ReadProgram(1))<0&&policy.AsSpan().IndexOf(m.ReadProgram(4))<0,"No final witness program is embedded as a contiguous policy byte sequence");
            var beforeHeld=Json(m.CaptureCommunicationSnapshot());var held=Experiment007DEvaluator.HeldOut(m,6,8);
            Check(held==16,"Learned two-program half-adder achieves 16/16 held-out raw pairs");
            Check(beforeHeld==Json(m.CaptureCommunicationSnapshot()),"Held-out evaluation cannot mutate live learner or expose held-out feedback");
            var concurrent=m.CaptureCheckpoint().Restore();concurrent.ClearOutputObservations();var tick=concurrent.CurrentTick;
            Check(concurrent.BeginOutputObservation(101)&&concurrent.BeginOutputObservation(102),"Learned circuit overlapping output rows reserved");
            Check(concurrent.Environment.ScheduleV3(0,128,101,tick+1,tick+10)&&concurrent.Environment.ScheduleV3(0,0,102,tick+2,tick+10)&&
                concurrent.Environment.ScheduleV3(2,0,102,tick+3,tick+10)&&concurrent.Environment.ScheduleV3(2,128,101,tick+4,tick+10),"Learned circuit overlapping input sequence queued");
            concurrent.RunUntil(tick+11);
            Check(JointOutputEvaluator.IsCorrect(concurrent.ReadOutputObservations(101),101,[1,4],[0,1])&&JointOutputEvaluator.IsCorrect(concurrent.ReadOutputObservations(102),102,[1,4],[0,0]),"VM-learned programs handle reverse-completing concurrent correlations");
            VerifyProvenance(m);
            var primary=Capture(m,held);
            var fresh=Experiment007DNetwork.Create();Experiment007DEvaluator.SetTraining(fresh,6,8);Experiment007DRunner.Run(fresh);
            Check(Json(primary)==Json(Capture(fresh,Experiment007DEvaluator.HeldOut(fresh,6,8))),"Exact fresh VM replay includes all candidates, decisions and publication");
            var controls=Controls();
            var evidence=Json(new{Version="007-D-v1",Primary=primary,Controls=controls,Checks=Checks.ToArray()});
            var resources=new{CpuMilliseconds=(process.TotalProcessorTime-cpu).TotalMilliseconds,WallMilliseconds=watch.Elapsed.TotalMilliseconds,
                AllocatedBytes=GC.GetTotalAllocatedBytes(true)-allocation,PeakWorkingSetBytes=process.PeakWorkingSet64};
            if(evidencePath!=null)
            {
                using(var file=File.Create(evidencePath))using(var gzip=new GZipStream(file,CompressionLevel.SmallestSize))gzip.Write(Encoding.UTF8.GetBytes(evidence));
                File.WriteAllText(evidencePath+".resources.json",Json(resources));
            }
            Console.WriteLine($"PASS 007-D: {Checks.Count} assertions; VM-authored joint learner; {state.Attempts} candidates; training 4/4; held-out {held}/16; SHA256={Hash(Encoding.UTF8.GetBytes(evidence))}");
            return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }

    private static object Capture(NeuralMachine m,int held)=>new{State=Experiment007DRunner.ReadState(m),HeldOutCorrect=held,
        Programs=new[]{new{Target=1,CodeHex=Convert.ToHexString(m.ReadProgram(1)),Sha256=Hash(m.ReadProgram(1))},new{Target=4,CodeHex=Convert.ToHexString(m.ReadProgram(4)),Sha256=Hash(m.ReadProgram(4))}},
        Final=m.CaptureCommunicationSnapshot(),Publication=m.CapturePublicationSnapshot(),Attempts=m.ReadCircuitAudit(),Audit=m.ReadAudit()};

    private static void VerifyProvenance(NeuralMachine m)
    {
        var ram=new byte[256];var stageCount=0;var trace=m.ReadAudit();
        foreach(var entry in trace)
        {
            if(entry.Actor==3&&entry.Operation=="ram-write")ram[int.Parse(entry.Detail,System.Globalization.CultureInfo.InvariantCulture)]=Convert.ToByte(entry.After,16);
            if(entry.Actor==3&&entry.Operation=="stage")
            {
                Check(entry.Success&&entry.After==Convert.ToHexString(ram.AsSpan(0,132)),"Candidate bytes reconstruct exactly from VM indirect RAM writes");stageCount++;
            }
        }
        var attempts=m.ReadCircuitAudit();
        Check(stageCount==attempts.Count*2,"Every joint candidate contains two VM-created STAGE buffers");
        Check(trace.Where(e=>e.Origin=="Core").All(e=>e.Tick==0),"No Core program/link action after freeze");
        Check(attempts.All(a=>a.Programs is {Length:2}&&a.Programs[0].Target==1&&a.Programs[1].Target==4),"Every proposal targets both configured endpoints");
        Check(attempts.All(a=>a.ExecutionValid&&a.LiveBeforeTrialSha256==a.LiveAfterTrialSha256),"All policy proposals are valid and joint trials preserve exact live circuit state");
        var stages=trace.Where(e=>e.Operation=="circuit-stage-v2"&&e.Success).ToArray();
        for(var i=0;i<attempts.Count;i++)
            Check(attempts[i].Programs![0].CodeHex==stages[2*i].After&&attempts[i].Programs![1].CodeHex==stages[2*i+1].After,"Prepared copies exactly match VM staging provenance");
        var commits=attempts.Where(a=>a.Committed).ToArray();byte previous=0;
        foreach(var a in commits){Check(a.ExposedScore>previous,"VM commits strictly increasing aggregate joint fitness");previous=a.ExposedScore;}
        Check(previous==Experiment007DRunner.ReadState(m).BestScore,"VM best score agrees with committed aggregate history");
        Check(m.GetStatistics().ProgramWrites==2*commits.Length,"Every accepted improvement publishes both programs atomically");
        var last=commits.Last();Check(last.Programs![0].CodeHex==Convert.ToHexString(m.ReadProgram(1))&&last.Programs![1].CodeHex==Convert.ToHexString(m.ReadProgram(4)),"Installed final programs derive from last VM-selected proposal");
        Check(m.CapturePublicationSnapshot().Authors.Length==0,"No stale staged work after learning");
    }

    private static object Summary(NeuralMachine m,string name,int held)=>new{Name=name,State=Experiment007DRunner.ReadState(m),HeldOutCorrect=held,
        CandidateCount=m.ReadCircuitAudit().Count,UniquePairs=m.ReadCircuitAudit().Select(a=>string.Join("/",a.Programs?.Select(p=>p.Sha256)??[])).Distinct().Count(),
        BestPrivateScore=m.ReadCircuitAudit().Select(a=>(int)a.TrainingScore).DefaultIfEmpty(0).Max(),Commits=m.ReadCircuitAudit().Count(a=>a.Committed),
        FinalProgramHashes=new[]{Hash(m.ReadProgram(1)),Hash(m.ReadProgram(4))},Statistics=m.GetStatistics()};

    private static object[] Controls()
    {
        var records=new List<object>();
        foreach(var specification in new[]{(Name:"swapped-output-functions",First:(byte)8,Second:(byte)6),(Name:"other-functions-OR-XNOR",First:(byte)14,Second:(byte)9)})
        {
            var m=Experiment007DNetwork.Create();Experiment007DEvaluator.SetTraining(m,specification.First,specification.Second);var state=Experiment007DRunner.Run(m);
            var held=Experiment007DEvaluator.HeldOut(m,specification.First,specification.Second);
            Check(state.BestScore==4&&held==16,"Same target-independent policy learns "+specification.Name);records.Add(Summary(m,specification.Name,held));
        }
        foreach(var condition in new[]{"no-score","no-code","no-publication"})
        {
            var m=Experiment007DNetwork.Create(feedbackEnabled:condition!="no-score",editingEnabled:condition!="no-code",publicationEnabled:condition!="no-publication");
            Experiment007DEvaluator.SetTraining(m,6,8);var state=Experiment007DRunner.Run(m);var held=Experiment007DEvaluator.HeldOut(m,6,8);
            Check(state.Done&&state.Attempts==256&&state.BestScore==0&&held==0,"Causal control remains neutral and terminates: "+condition);
            Check(m.ReadProgram(1).SequenceEqual(new byte[]{(byte)OpCode.Halt})&&m.ReadProgram(4).SequenceEqual(new byte[]{(byte)OpCode.Halt}),"Control never imports a private reference: "+condition);
            if(condition!="no-code")Check(m.ReadCircuitAudit().Count==256&&m.ReadCircuitAudit().Select(a=>string.Join("/",a.Programs!.Select(p=>p.Sha256))).Distinct().Count()==256,"VM traversal covers all 256 syntactically distinct pairs: "+condition);
            if(condition=="no-score")Check(m.ReadCircuitAudit().All(a=>a.ExposedScore==0)&&m.ReadCircuitAudit().Any(a=>a.TrainingScore==4),"No-score still evaluates a correct pair privately without leaking aggregate score");
            records.Add(Summary(m,condition,held));
        }
        var unsupported=Experiment007DNetwork.Create();Experiment007DEvaluator.SetTraining(unsupported,15,15);var unsuccessful=Experiment007DRunner.Run(unsupported);
        Check(unsuccessful.Done&&unsuccessful.Attempts==256&&unsuccessful.BestScore<4,"Unsupported function pair terminates honestly at exhaustive budget");records.Add(Summary(unsupported,"outside-restricted-grammar",Experiment007DEvaluator.HeldOut(unsupported,15,15)));
        var resumed=Experiment007DNetwork.Create(start:37);Experiment007DEvaluator.SetTraining(resumed,6,8);Experiment007DRunner.Run(resumed,5);
        var checkpoint=resumed.CaptureCheckpoint();var restored=checkpoint.Restore();Experiment007DRunner.Run(resumed);Experiment007DRunner.Run(restored);
        Check(Json(Capture(resumed,16))==Json(Capture(restored,16)),"VM policy RAM and candidate budget resume exactly from checkpoint");
        Check(Experiment007DRunner.ReadState(resumed).BestScore==4&&Experiment007DEvaluator.HeldOut(resumed,6,8)==16,"Predeclared rotated traversal also learns the joint reference");records.Add(Summary(resumed,"start-37-resume",16));
        var left=Experiment007DNetwork.Create(feedbackEnabled:false);var right=Experiment007DNetwork.Create(feedbackEnabled:false);
        Experiment007DEvaluator.SetTraining(left,6,8);Experiment007DEvaluator.SetTraining(right,8,6);Experiment007DRunner.Run(left,8);Experiment007DRunner.Run(right,8);
        Check(left.ReadMemory(3).SequenceEqual(right.ReadMemory(3))&&left.ReadProgram(3).SequenceEqual(right.ReadProgram(3)),"Changed labels do not enter learner RAM or program with aggregate feedback disabled");
        Check(left.ReadCircuitAudit().Select(a=>a.TrainingScore).SequenceEqual(right.ReadCircuitAudit().Select(a=>a.TrainingScore))==false,"Isolation control actually changes private evaluation scores");
        var cancelled=Experiment007DNetwork.Create();Experiment007DEvaluator.SetTraining(cancelled,6,8);var before=Json(cancelled.CaptureCommunicationSnapshot());
        using(var token=new CancellationTokenSource()){token.Cancel();try{Experiment007DRunner.Run(cancelled,cancellationToken:token.Token);Check(false,"Cancelled runner executed");}catch(OperationCanceledException){}}
        Check(before==Json(cancelled.CaptureCommunicationSnapshot()),"Cancellation before wake-up preserves machine exactly");
        var unavailable=Experiment007DNetwork.Create();Experiment007DRunner.Run(unavailable,3);
        Check(Experiment007DRunner.ReadState(unavailable).BestScore==0&&unavailable.ReadCircuitAudit().All(a=>!a.ExecutionValid&&!a.Committed)&&unavailable.ReadMemory(3).AsSpan(200,44).ToArray().All(b=>b==0),"Unavailable training clears response and cannot produce an accepted program");
        return records.ToArray();
    }
}
