using System.Text.Json;
using System.Text;
using System.IO.Compression;
using System.Diagnostics;
using System.Security.Cryptography;
using Anam.Engine;
using Anam.Experiments;
namespace Anam.Tests;
/// <summary>Engineering-only private witness; no learner or scientific benchmark.</summary>
internal static class Experiment007BTests
{
    private static readonly List<string> Checks = [];
    private static void Check(bool ok, string name) { if (!ok) throw new InvalidOperationException(name); Checks.Add(name); }
    private static string Json<T>(T value) => JsonSerializer.Serialize(value);
    private static string Digest(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    public static int RunAll(string? evidencePath = null)
    {
        try {
            Checks.Clear(); var process = Process.GetCurrentProcess(); var cpu = process.TotalProcessorTime;
            var allocated = GC.GetTotalAllocatedBytes(true); var watch = Stopwatch.StartNew();
            var first = Baseline(); var second = Baseline();
            Check(first == second, "B1 fresh VM exact replay");
            var concurrent = Baseline(3);
            ObservationControls();
            var protocols = ProtocolTests(); var scoring = ScoringTests(); var trials = TrialTests();
            var measurements = new[] { Measure(0), Measure(3) };
            var evidence = Json(new { Version = "007-B-v1", Baseline = JsonSerializer.Deserialize<JsonElement>(first),
                ConcurrentSerialized = JsonSerializer.Deserialize<JsonElement>(concurrent), Protocols = protocols, Scoring = scoring, Trials = trials, Checks = Checks.ToArray() });
            var resources = new { CpuMilliseconds = (process.TotalProcessorTime-cpu).TotalMilliseconds, WallMilliseconds = watch.Elapsed.TotalMilliseconds,
                AllocatedBytes = GC.GetTotalAllocatedBytes(true)-allocated, PeakWorkingSetBytes = process.PeakWorkingSet64, Measurements = measurements };
            if (evidencePath != null)
            {
                using (var file = File.Create(evidencePath)) using (var gzip = new GZipStream(file, CompressionLevel.SmallestSize))
                    gzip.Write(Encoding.UTF8.GetBytes(evidence));
                File.WriteAllText(evidencePath + ".resources.json", Json(resources));
            }
            Console.WriteLine($"PASS 007-B: {Checks.Count} assertions; 4/4 training, 16/16 held-out; trace SHA256={Digest(evidence)}");
            return 0;
        } catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
    private static string Baseline(int protocol = 0)
    {
        var m = Create(protocol: protocol); var records = new List<object>(); ushort correlation = 0;
        foreach (var inputs in new[] { new byte[] {0,128}, new byte[] {1,127,129,255} })
        foreach (var a in inputs) foreach (var b in inputs)
        {
            correlation++; Check(m.BeginOutputObservation(correlation), "reserve observation");
            var tick = m.CurrentTick;
            Check(Schedule(m,0,a,correlation,tick+1,tick+8), "input A");
            Check(Schedule(m,2,b,correlation,tick+2,tick+8), "input B");
            m.RunUntil(tick+8);
            var actual = m.ReadOutputObservations(correlation); var total = (a>127?1:0)+(b>127?1:0);
            Check(JointOutputEvaluator.IsCorrect(actual,correlation,[1,4],[(byte)(total%2),(byte)(total/2)]), "joint reference");
            records.Add(new { actual, Snapshot=m.CaptureCommunicationSnapshot() });
        }
        return JsonSerializer.Serialize(records);
    }
    private static byte[] Witness(bool carry)
    {
        var code = Experiment006SynthesisScaffold.Frame();
        // Independently authored private reference: existing grammar cells, no added opcodes.
        byte[] cells = carry
            ? [(byte)OpCode.Add, 0, 1, 0, (byte)OpCode.GreaterThan, 2, 0, 3, 0, 0, 0, 0]
            : [(byte)OpCode.Subtract, 0, 1, 0, (byte)OpCode.GreaterThan, 2, 0, 2, 0, 0, 0, 0];
        cells.CopyTo(code, Experiment006SynthesisScaffold.CellStart);
        new BytecodeVerifier().Verify(code);
        return code;
    }

    private static NeuralMachine Create(string mode = "baseline", bool duplicates = false, int protocol = 0, int capacity = 3, bool reverseOutputs = false, CircuitTrialLimits? trial = null, int? sensorCapacity = null)
    {
        var m = new NeuralMachine(Experiment006CircuitFixture.Options with { CorrelationProtocolVersion = protocol });
        var assembler = new BytecodeAssembler();
        var source = Experiment006SynthesisScaffold.Sensor;
        if (duplicates) source = source.Replace("SEND R0", "SEND R0\nSEND R0");
        foreach (var id in new[] { 0, 2 }) m.Core.InstallProgram(id, assembler.Assemble(source), true, "Host I/O predicate");
        m.Core.InstallProgram(1, mode == "fault" ? assembler.Assemble("again: JMP again") : mode == "neutral-sum" ? [(byte)OpCode.Halt] : Witness(mode == "swapped"), true, "Private host reference; no learner access");
        m.Core.InstallProgram(4, mode == "neutral-carry" ? [(byte)OpCode.Halt] : Witness(mode != "swapped"), true, "Private host reference; no learner access");
        foreach (var sensor in new[] { 0, 2 })
        foreach (var output in reverseOutputs ? new[] { 4, 1 } : new[] { 1, 4 })
            if (!(sensor == 0 && ((mode == "route-sum" && output == 1) || (mode == "route-carry" && output == 4))))
                m.Core.Connect(sensor, output, 1);
        m.Core.ConfigureOutputObservation(new() { Endpoints = [1, 4], Capacity = 32 });
        if (protocol == 3)
        {
            foreach (var id in new[] { 0, 2 }) m.Core.ConfigureCorrelationReceiver(new() { Target=id, Sources=[255], Capacity=sensorCapacity ?? capacity });
            foreach (var id in new[] { 1, 4 }) m.Core.ConfigureCorrelationReceiver(new() { Target=id, Sources=[0,2], Capacity=capacity });
            if (trial != null) m.Core.ConfigureCorrelationReceiver(new() { Target=3, Sources=[255], Capacity=capacity, ScratchLength=0 });
        }
        if (trial != null)
        {
            byte[] descriptor = [1,4,0,1,2,4,255,0]; // No program staging or private witness bytes in author RAM/code.
            var author = new StringBuilder();
            for (var i=0;i<descriptor.Length;i++) author.AppendLine($"CONST R0 {descriptor[i]}\nSTR {192+i} R0");
            author.AppendLine("CONST R0 192\nCONST R1 8\nCBEGIN R0 R1 R2\nSTR 248 R2\nCTRIAL R2 R3\nSTR 249 R2\nSTR 251 R3\nCABORT\nHALT");
            m.Core.InstallProgram(3, assembler.Assemble(author.ToString()), true, "Generic observe-only engineering transaction driver");
            m.Core.ConfigureCircuitTrials(trial);
        }
        m.Core.Freeze();
        return m;
    }


    private static bool Schedule(NeuralMachine m, int source, byte value, ushort correlation, long tick, long deadline)
        => m.Options.CorrelationProtocolVersion == 3 ? m.Environment.ScheduleV3(source,value,correlation,tick,deadline) : m.Environment.ScheduleV2(source,value,correlation,tick,deadline);
    private static void Pair(NeuralMachine m, ushort correlation, byte a, byte b, long first, long second, long deadline, bool reverse=false)
    {
        Check(m.BeginOutputObservation(correlation), "reserve pair");
        Check(Schedule(m, reverse?2:0, reverse?b:a, correlation,first,deadline), "queue first source");
        Check(Schedule(m, reverse?0:2, reverse?a:b, correlation,second,deadline), "queue second source");
    }
    private static bool Correct(NeuralMachine m, ushort c, byte sum, byte carry) => JointOutputEvaluator.IsCorrect(m.ReadOutputObservations(c),c,[1,4],[sum,carry]);
    private static object[] ProtocolTests()
    {
        var records = new List<object>();
        foreach (var count in new[] {2,3}) foreach (var reverse in new[] {false,true})
        {
            var m=Create(protocol:3,capacity:count,reverseOutputs:reverse,duplicates:true);
            for (ushort c=1;c<=count;c++) Pair(m,c,(byte)(c==2?0:128),128,c,count+c,12,reverse);
            m.RunUntil(count+1); // A-source groups remain pending while B events are still scheduled.
            var checkpoint=m.CaptureCheckpoint(); var copy=checkpoint.Restore();
            m.RunUntil(13); copy.RunUntil(13);
            for(ushort c=1;c<=count;c++) Check(Correct(m,c,(byte)(c==2?1:0),(byte)(c==2?0:1)), $"{count} overlapping correlations, reversed={reverse}, c={c}");
            Check(Json(m.CaptureCommunicationSnapshot())==Json(copy.CaptureCommunicationSnapshot()) && Json(m.ReadAudit())==Json(copy.ReadAudit()), "pending snapshot restore exact replay");
            var again=checkpoint.Restore(); again.RunUntil(13);
            Check(Json(copy.CaptureCommunicationSnapshot())==Json(again.CaptureCommunicationSnapshot()), "checkpoint does not alias restored state");
            records.Add(new { Count=count, Reverse=reverse, Final=m.CaptureCommunicationSnapshot(), Audit=m.ReadAudit() });
        }
        foreach (var mode in new[] {"neutral-sum","neutral-carry","route-sum","route-carry","swapped","fault"})
        {
            var m=Create(mode,protocol:3); Pair(m,1,128,0,1,5,8); m.RunUntil(9);
            Check(!Correct(m,1,1,0), "identity/missing/fault control "+mode);
            var rows=m.ReadOutputObservations(1);
            if(mode.StartsWith("neutral") || mode.StartsWith("route")) Check(rows.All(r=>r.ExecutionValid) && rows.Any(r=>!r.Ready), "valid but incomplete "+mode);
            if(mode=="fault") Check(rows.All(r=>!r.ExecutionValid),"VM fault invalidates all observed outputs");
            records.Add(new { Mode=mode, Outputs=rows });
        }
        var delayed=Create(protocol:3); Pair(delayed,1,0,0,1,6,8); delayed.RunUntil(6);
        Check(delayed.ReadOutputObservations(1).All(o=>!o.Completed),"unfinished scheduler not completed");
        delayed.RunUntil(9); Check(Correct(delayed,1,0,0),"delayed zero/zero outputs are present");
        var missing=Create("neutral-carry",protocol:3); Pair(missing,1,128,128,1,2,8); missing.RunUntil(9);
        Check(missing.ReadOutputObservations(1)[0] is { Value:0, Ready:true } && missing.ReadOutputObservations(1)[1] is { Value:0, Ready:false },"valid zero differs from missing zero");
        var expired=Create(protocol:3); Pair(expired,1,128,128,1,1,1); expired.RunUntil(3);
        Check(expired.ReadOutputObservations(1).All(o=>!o.Ready),"expired transport events never produce readiness");
        Check(expired.CaptureCommunicationSnapshot().Receivers.Where(r=>r.Contract.Target is 1 or 4).All(r=>r.Rejected==2),"expired delivery explicitly rejected");
        var mismatch=Create(protocol:3);
        Check(mismatch.BeginOutputObservation(1) && mismatch.BeginOutputObservation(2),"mismatch reservations");
        Check(Schedule(mismatch,0,128,1,1,8) && Schedule(mismatch,2,128,2,2,8),"mismatched sources queued"); mismatch.RunUntil(9);
        Check(mismatch.ReadOutputObservations(1).All(o=>!o.Ready) && mismatch.ReadOutputObservations(2).All(o=>!o.Ready),"correlations cannot cross-pair");
        Check(mismatch.CaptureCommunicationSnapshot().Receivers.Where(r=>r.Contract.Target is 1 or 4).All(r=>r.Expired==2),"incomplete expiration recorded");
        var full=Create(protocol:3,capacity:2,sensorCapacity:3);
        for(ushort c=1;c<=3;c++) Pair(full,c,128,128,c,c+4,12);
        full.RunUntil(11);
        Check(Correct(full,1,0,1)&&Correct(full,2,0,1)&&full.ReadOutputObservations(3).All(o=>!o.Ready),"capacity rejection never masquerades as output");
        Check(full.CaptureCommunicationSnapshot().Receivers.Any(r=>r.Rejected>0)&&full.CaptureCommunicationSnapshot().Receivers.All(r=>r.Slots.Length<=r.Contract.Capacity),"bounded capacity and explicit rejection");
        Check(full.CaptureCommunicationSnapshot().Receivers.Where(r=>r.Contract.Target is 1 or 4).All(r=>r.Rejected==2 && r.PeakOccupancy==2),"computational receivers explicitly reject third epoch");
        records.Add(new { Kind="Capacity", Final=full.CaptureCommunicationSnapshot(), Audit=full.ReadAudit() });
        full.RunUntil(13); full.ClearOutputObservations(); Pair(full,1,0,128,14,15,20); full.RunUntil(21);
        Check(Correct(full,1,1,0),"completed identifier reused after deadline cleanup");
        mismatch.ClearOutputObservations(); Pair(mismatch,1,128,128,10,11,17); mismatch.RunUntil(18);
        Check(Correct(mismatch,1,0,1),"expired identifier reused after cleanup");
        var deadlines=Create(protocol:3); Check(deadlines.BeginOutputObservation(1),"deadline row");
        Check(Schedule(deadlines,0,128,1,1,8)&&Schedule(deadlines,2,128,1,2,9),"deadline mismatch queue");deadlines.RunUntil(10);
        Check(deadlines.ReadOutputObservations(1).All(o=>!o.Ready),"deadline mismatch rejected");
        var duplicate=Create(duplicates:true,protocol:0);Pair(duplicate,1,128,0,1,2,8);duplicate.RunUntil(9);
        Check(Correct(duplicate,1,1,0),"duplicate input/output observations idempotent");
        var observer=Create(); for(ushort c=1;c<=32;c++) Check(observer.BeginOutputObservation(c),"bounded observer reservation");
        Check(!observer.BeginOutputObservation(33)&&!observer.BeginOutputObservation(1),"observer capacity/duplicate reservation checked");
        Check(!Create(protocol:3).Environment.ScheduleV2(0,0,1,1,8),"v3 rejects legacy input API");
        Check(!Create().Environment.ScheduleV3(0,0,1,1,8),"v2 rejects v3 input API");
        return records.ToArray();
    }
    private static object ScoringTests()
    {
        OutputObservation[] good=[new(1,1,0,true,true,true),new(1,4,0,true,true,true)];
        Check(JointOutputEvaluator.IsCorrect(good,1,[1,4],[0,0]),"both zero outputs correct");
        foreach(var expected in new byte[][]{[0,1],[1,0],[1,1]}) Check(!JointOutputEvaluator.IsCorrect(good,1,[1,4],expected),"joint scoring rejects one/both incorrect");
        foreach(var index in new[]{0,1})
        {
            foreach(var replacement in new[]{good[index] with{Ready=false},good[index] with{Endpoint=7},good[index] with{Correlation=2},good[index] with{Completed=false},good[index] with{ExecutionValid=false}})
            {var altered=good.ToArray();altered[index]=replacement;Check(!JointOutputEvaluator.IsCorrect(altered,1,[1,4],[0,0]),"joint rejection "+Json(replacement));}
        }
        OutputObservation[] distinct=[good[0] with{Value=1},good[1]];
        Check(!JointOutputEvaluator.IsCorrect([distinct[0] with{Endpoint=4},distinct[1] with{Endpoint=1}],1,[1,4],[1,0]),"swapped output identities fail scoring");
        Check(!JointOutputEvaluator.IsCorrect([good[0],good[0]],1,[1,4],[0,0]),"duplicate outputs cannot substitute missing endpoint");
        var buffer=new byte[BehaviorResponseV2.Size(4,2)];
        Check(BehaviorResponseV2.Write(buffer,2,4,[1,4],[good],true),"behavior valid encoding");var bytes=Convert.ToHexString(buffer);
        Check(bytes.StartsWith("0201020001000100070100040007",StringComparison.Ordinal),"deterministic response layout");
        foreach(var invalid in new[]{0,1,3}){Array.Fill(buffer,(byte)255);Check(!BehaviorResponseV2.Write(buffer,invalid,4,[1,4],[good],true)&&buffer.All(b=>b==0),"unsupported response version clears stale data");}
        Array.Fill(buffer,(byte)255);Check(!BehaviorResponseV2.Write(buffer,2,4,[1,4],[good],false)&&buffer.All(b=>b==0),"invalid response clears stale data");
        var small=new byte[BehaviorResponseV2.Size(1,2)];Array.Fill(small,(byte)255);
        Check(!BehaviorResponseV2.Write(small,2,1,[1,4],[good,good],true)&&small.All(b=>b==0),"response capacity clears stale data");
        return new { Layout=bytes };
    }
    private static CircuitTrialLimits Limits(bool feedback=true,int capacity=4) => new() { ContractVersion=4,OutputEndpoints=[1,4],OutputNeuron=1,
        BehaviorVersion=2,BehaviorAddress=200,BehaviorCapacity=capacity,FeedbackEnabled=feedback,MaximumInstructions=4096,MaximumAuditRecords=256 };
    private static JointCircuitTrainingCase[] Training(bool changed=false) => (from a in new byte[]{0,128} from b in new byte[]{0,128}
        let total=(a>127?1:0)+(b>127?1:0) select new JointCircuitTrainingCase([new(0,a),new(2,b)],changed?[0,0]:[(byte)(total%2),(byte)(total/2)])).ToArray();
    private static NeuralMachine Trial(int protocol=0,string mode="baseline",bool feedback=true,bool changed=false,int capacity=4)
    {
        var m=Create(mode,protocol:protocol,trial:Limits(feedback,capacity));m.Environment.SetJointCircuitTraining(Training(changed));
        Check(Schedule(m,3,0,1,1,2),"trial driver queued");m.RunUntil(1);return m;
    }
    private static object[] TrialTests()
    {
        var rows=new List<object>();
        foreach(var protocol in new[]{0,3})
        {
            var trial=Trial(protocol);var audit=trial.ReadCircuitAudit().Single();var ram=trial.ReadMemory(3);
            Check(audit.ExecutionValid&&audit.TrainingScore==4&&audit.ExposedScore==4&&ram[249]==1&&ram[251]==4,"joint CTRIAL 4/4 protocol "+protocol);
            Check(audit.Evaluations.Length==8&&audit.Evaluations.All(e=>e.Outputs!.Length==2&&e.Correct),"two replay observations per training case");
            Check(audit.LiveBeforeTrialSha256==audit.LiveAfterTrialSha256,"joint trial isolates live circuit");
            Check(!audit.Committed && audit.CandidateHex=="","no private witness staged or committed");
            var changed=Trial(protocol,feedback:false,changed:true);var disabled=Trial(protocol,feedback:false);
            Check(changed.ReadCircuitAudit()[0].TrainingScore!=disabled.ReadCircuitAudit()[0].TrainingScore,"changed private labels change evaluator score");
            Check(changed.ReadMemory(3).SequenceEqual(disabled.ReadMemory(3)),"expected labels cannot affect feedback-disabled learner RAM");
            Check(changed.ReadProgram(3).SequenceEqual(disabled.ReadProgram(3)),"private labels/witness absent from author code");
            Check(ram.AsSpan(200,44).SequenceEqual(disabled.ReadMemory(3).AsSpan(200,44)),"behavior bytes contain actual outputs only");
            var missing=Trial(protocol,"neutral-carry");Check(missing.ReadMemory(3)[249]==1&&missing.ReadMemory(3)[251]==0,"missing output remains execution-valid with zero joint score");
            Check(missing.ReadMemory(3)[213]==6,"missing endpoint feedback flags: completed and valid without ready");
            var unavailable=Trial(protocol,capacity:1);Check(unavailable.ReadMemory(3).AsSpan(200,14).ToArray().All(b=>b==0),"unavailable trial response clear");
            var fault=Trial(protocol,"fault");Check(fault.ReadMemory(3)[249]==0&&fault.ReadMemory(3).AsSpan(200,44).ToArray().All(b=>b==0),"VM fault clears response");
            rows.Add(new { Protocol=protocol, Audit=audit, LearnerRam=Convert.ToHexString(ram), DisabledRam=Convert.ToHexString(disabled.ReadMemory(3)) });
        }
        return rows.ToArray();
    }
    private static object Measure(int protocol)
    {
        // Identical serialized workload and VM limits; transport selection is the only difference.
        var process=Process.GetCurrentProcess();var cpu=process.TotalProcessorTime;var alloc=GC.GetTotalAllocatedBytes(true);var timer=Stopwatch.StartNew();
        var m=Create(protocol:protocol);ushort c=0;
        for(var repeat=0;repeat<250;repeat++) foreach(var a in new byte[]{0,128}) foreach(var b in new byte[]{0,128})
        {m.ClearOutputObservations();c++;var tick=m.CurrentTick;Pair(m,c,a,b,tick+1,tick+2,tick+8);m.RunUntil(tick+9);
            var total=(a>127?1:0)+(b>127?1:0);
            if(!Correct(m,c,(byte)(total%2),(byte)(total/2))) throw new InvalidOperationException("Measured workload must remain correct.");}
        var snapshot=m.CaptureCommunicationSnapshot();
        return new { Protocol=protocol==0?2:3,Cases=1000,Instructions=m.GetStatistics().ExecutedInstructions,Events=m.GetStatistics().DeliveredSpikes,
            Spikes=m.GetStatistics().TransmittedSpikes,QueuePeak=snapshot.PeakQueueOccupancy,PendingPeak=snapshot.Receivers.Select(r=>r.PeakOccupancy).DefaultIfEmpty(0).Max(),
            CpuMilliseconds=(process.TotalProcessorTime-cpu).TotalMilliseconds,WallMilliseconds=timer.Elapsed.TotalMilliseconds,
            AllocatedBytes=GC.GetTotalAllocatedBytes(true)-alloc,WorkingSetBytes=process.WorkingSet64 };
    }

    private static void ObservationControls()
    {
        foreach(var conflict in new[]{false,true})
        {
            var m=new NeuralMachine(Experiment006CircuitFixture.Options);var assembler=new BytecodeAssembler();
            foreach(var id in new[]{0,2}) {m.Core.InstallProgram(id,assembler.Assemble("READ R0\nSEND R0\nHALT"));m.Core.Connect(id,1,1);}
            m.Core.InstallProgram(1,assembler.Assemble("CORRELATION R6 R7\nSTR 2 R6\nSTR 3 R7\nREAD R0\nSTR 0 R0\nCONST R0 1\nSTR 1 R0\nHALT"));
            m.Core.ConfigureOutputObservation(new(){Endpoints=[1,4]});m.Core.Freeze();
            Pair(m,1,0,(byte)(conflict?1:0),1,2,8);m.RunUntil(9);
            var actual=m.ReadOutputObservations(1);
            Check(actual[0].Ready&&actual[0].Value==0&&actual[0].ExecutionValid==!conflict,"actual duplicate output observation conflict="+conflict);
            Check(!actual[1].Ready,"wrong endpoint cannot populate second output");
        }
        var cancelled=Create(protocol:3);Pair(cancelled,1,128,128,1,2,8);
        using(var source=new CancellationTokenSource()) {source.Cancel();try{cancelled.RunUntil(9,source.Token);}catch(OperationCanceledException){}}
        Check(cancelled.ReadOutputObservations(1).All(o=>!o.ExecutionValid),"interrupted execution cannot appear valid");
        var checkpoint=cancelled.CaptureCheckpoint();Check(Json(cancelled.CaptureCommunicationSnapshot())==Json(checkpoint.Restore().CaptureCommunicationSnapshot()),"interruption status survives checkpoint");
        // A successful response is followed by an unavailable trial, which must clear all prior values.
        var stale=Trial();stale.Environment.SetJointCircuitTraining(Enumerable.Repeat(Training()[0],5).ToArray());
        Check(Schedule(stale,3,0,2,2,3),"second trial scheduled");stale.RunUntil(2);
        Check(stale.ReadMemory(3).AsSpan(200,44).ToArray().All(b=>b==0),"unavailable subsequent trial clears previously valid response");
        // Held-out execution is external to the training fork and cannot mutate learner response RAM.
        var held=Trial();var before=held.ReadMemory(3);Pair(held,2,129,255,2,3,9);held.RunUntil(10);
        Check(held.ReadMemory(3).SequenceEqual(before),"held-out execution never enters learner response");
        var copied=Create(trial:Limits());var samples=Training();copied.Environment.SetJointCircuitTraining(samples);
        foreach(var sample in samples) Array.Fill(sample.ExpectedOutputs,(byte)255);
        Check(Schedule(copied,3,0,1,1,2),"copied training trial");copied.RunUntil(1);
        Check(copied.ReadMemory(3)[251]==4,"training labels defensively copied");
        try {new NeuralMachine(Experiment006CircuitFixture.Options).Core.ConfigureOutputObservation(new(){Version=2,Endpoints=[1,4]});Check(false,"unsupported observer version accepted");}catch(ArgumentException){Check(true,"observer version rejected");}
        try {Create(trial:Limits() with{BehaviorAddress=240});Check(false,"response RAM overflow accepted");}catch(ArgumentException){Check(true,"response RAM capacity enforced");}
    }
}
