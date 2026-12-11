using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;

namespace Anam.Tests;

/// <summary>Private transaction engineering driver; never a learning policy or scientific synthesis run.</summary>
internal static class Experiment007CTests
{
    private static readonly List<string> Checks = [];
    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
        Checks.Add(description);
    }
    private static string Json<T>(T value) => JsonSerializer.Serialize(value);
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    public static int RunAll(string? evidencePath = null)
    {
        try
        {
            Checks.Clear(); var process = Process.GetCurrentProcess(); var cpu = process.TotalProcessorTime;
            var allocated = GC.GetTotalAllocatedBytes(true); var timer = Stopwatch.StartNew();
            var baseline = Reproduce(); var fresh = Reproduce();
            Check(Json(baseline) == Json(fresh), "Fresh VM exact publication and response replay");
            var controls = Controls();
            var evidence = Json(new { Version = "007-C-v1", Baseline = baseline, Controls = controls, Checks = Checks.ToArray() });
            var resources = new { CpuMilliseconds = (process.TotalProcessorTime-cpu).TotalMilliseconds,
                WallMilliseconds = timer.Elapsed.TotalMilliseconds, AllocatedBytes = GC.GetTotalAllocatedBytes(true)-allocated,
                PeakWorkingSetBytes = process.PeakWorkingSet64 };
            if (evidencePath != null)
            {
                using (var file = File.Create(evidencePath)) using (var gzip = new GZipStream(file, CompressionLevel.SmallestSize)) gzip.Write(Encoding.UTF8.GetBytes(evidence));
                File.WriteAllText(evidencePath + ".resources.json", Json(resources));
            }
            Console.WriteLine($"PASS 007-C: {Checks.Count} assertions; atomic two-program publication; 4/4 training, 16/16 held-out; SHA256={Hash(evidence)}");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    private static CircuitTrialLimits Limits => new() { ContractVersion=4, OutputEndpoints=[1,4], OutputNeuron=1,
        BehaviorVersion=2, BehaviorAddress=200, BehaviorCapacity=4, MultiProgramVersion=1,
        MaximumStagedPrograms=2, MaximumStagedBytes=264, MaximumInstructions=4096, MaximumAuditRecords=256 };

    // Commands 0/1 stage independent slots; 2 prepares; 3 trials; 4 commits; 5 aborts; 6 creates an author VM fault.
    private static string Driver(byte[] first, byte[] second, byte[]? descriptor = null, int secondTarget = 4)
    {
        var b = new StringBuilder("READ R7\n");
        for (var command=0; command<=7; command++) b.AppendLine($"JZ R7 command_{command}\nCONST R6 1\nSUB R7 R6");
        b.AppendLine("HALT");
        void Write(byte[] bytes, int address) { for(var i=0;i<bytes.Length;i++) b.AppendLine($"CONST R0 {bytes[i]}\nSTR {address+i} R0"); }
        void Begin(byte[] bytes) { Write(bytes,160); b.AppendLine($"CONST R0 160\nCONST R1 {bytes.Length}\nCBEGIN R0 R1 R2\nSTR 248 R2\nHALT"); }
        for(var slot=0;slot<2;slot++)
        {
            var bytes=slot==0?first:second;
            b.AppendLine($"command_{slot}:");Write(bytes,0);
            b.AppendLine($"CONST R0 {bytes.Length}\nSTAGE R0"); Begin([2,0,(byte)(slot==0?1:secondTarget)]);
        }
        b.AppendLine("command_2:");
        Begin(descriptor ?? [2,1,4,0,1,2,4,2,1,4,4,0,1,255,0,4,255,2,1,255,2,4,255]);
        b.AppendLine("command_3: CTRIAL R2 R3\nSTR 249 R2\nSTR 251 R3\nHALT");
        b.AppendLine("command_4: CCOMMIT R2\nSTR 250 R2\nHALT");
        b.AppendLine("command_5: CABORT\nHALT");
        b.AppendLine("command_6: JMP command_6");
        b.AppendLine("command_7: CONST R0 255\nSTR 0 R0\nCONST R0 1\nSTAGE R0\nHALT");
        return b.ToString();
    }

    private static NeuralMachine Create(CircuitTrialLimits? limits = null, byte[]? first = null, byte[]? second = null,
        byte[]? descriptor = null, int secondTarget=4, bool secondAuthor=false, bool modify=true)
    {
        var m=new NeuralMachine(Experiment006CircuitFixture.Options with { CorrelationProtocolVersion=3, SelfModificationEnabled=modify });
        var assembler=new BytecodeAssembler();
        foreach(var id in new[]{0,2}) m.Core.InstallProgram(id,assembler.Assemble(Experiment006SynthesisScaffold.Sensor),true,"Unchanged predicate sensor");
        foreach(var id in new[]{1,4}) m.Core.InstallProgram(id,[(byte)OpCode.Halt],true,"Neutral pre-publication endpoint");
        m.Core.InstallProgram(3,assembler.Assemble(Driver(first??Witness(false),second??Witness(true),descriptor,secondTarget),4096),true,"Private engineering byte-transcription driver; not a learner");
        if(secondAuthor) m.Core.InstallProgram(5,assembler.Assemble(Driver(Witness(false),Witness(true)),4096),true,"Independent engineering transaction driver");
        m.Core.ConfigureOutputObservation(new(){Endpoints=[1,4],Capacity=32});
        foreach(var id in new[]{0,2,3}.Concat(secondAuthor?new[]{5}:[])) m.Core.ConfigureCorrelationReceiver(new(){Target=id,Sources=[255],Capacity=3,ScratchLength=id is 3 or 5?0:8});
        foreach(var id in new[]{1,4}) m.Core.ConfigureCorrelationReceiver(new(){Target=id,Sources=[0,2],Capacity=3});
        m.Core.ConfigureCircuitTrials(limits??Limits);m.Core.Freeze();m.Environment.SetJointCircuitTraining(Training());return m;
    }
    private static JointCircuitTrainingCase[] Training(bool alter=false) => (from a in new byte[]{0,128} from b in new byte[]{0,128}
        let n=(a>127?1:0)+(b>127?1:0) select new JointCircuitTrainingCase([new(0,a),new(2,b)],alter?[0,0]:[(byte)(n%2),(byte)(n/2)])).ToArray();
    private static void Activate(NeuralMachine m, byte command, int author=3)
    {
        var tick=m.CurrentTick;
        Check(m.Environment.ScheduleV3(author,command,(ushort)(tick+1),tick+1,tick+2),"Driver queued");m.RunUntil(tick+3);
    }
    private static string Circuit(NeuralMachine m) => Json(m.CaptureCircuitState(0,1,2,4));
    private static void Prepare(NeuralMachine m, int author=3)
    {
        Activate(m,0,author);Check(m.ReadMemory(author)[248]==1,"First program staged");
        Activate(m,1,author);Check(m.ReadMemory(author)[248]==1,"Second program staged");
        Activate(m,2,author);Check(m.ReadMemory(author)[248]==1,"Complete program set prepared");
    }
    private static object Reproduce()
    {
        var m=Create();var before=Circuit(m);Activate(m,0);
        Check(Circuit(m)==before,"First stage cannot publish first endpoint");
        Check(m.CapturePublicationSnapshot().Authors.Single().Programs.Single().Target==1,"First staged target identity");
        var checkpoint=m.CaptureCheckpoint();var restored=checkpoint.Restore();
        Activate(m,1);Activate(restored,1);
        Check(Json(m.CapturePublicationSnapshot())==Json(restored.CapturePublicationSnapshot()),"Partially staged checkpoint restores owned bytes and budget");
        Check(m.CapturePublicationSnapshot().Authors.Single().Programs.Sum(p=>p.CodeHex.Length/2)==264,"264 bytes retained across two slots, 256-byte RAM unchanged");
        Activate(m,2);Activate(restored,2);Check(m.ReadMemory(3)[248]==1,"Prepare succeeds");
        Check(m.CapturePublicationSnapshot().Authors.Length==0,"Prepare consumes staging slots");
        Check(Circuit(m)==before,"Prepare leaves live programs RAM links and events untouched");
        Activate(m,3);Activate(restored,3);
        Check(m.ReadMemory(3)[249]==1&&m.ReadMemory(3)[251]==4,"Joint isolated trial scores 4/4");
        Check(Circuit(m)==before,"Trial does not publish programs or import fork RAM/links/events");
        Check(m.ReadCircuitAudit().Single().LiveBeforeTrialSha256==m.ReadCircuitAudit().Single().LiveAfterTrialSha256,"Trial exact isolation hashes");
        Activate(m,4);Activate(restored,4);
        Check(m.ReadMemory(3)[250]==1&&m.ReadProgram(1).SequenceEqual(Witness(false))&&m.ReadProgram(4).SequenceEqual(Witness(true)),"One commit publishes both exact programs");
        Check(m.GetStatistics().ProgramWrites==2&&m.CaptureSnapshot().Synapses.Length==4,"One commit publishes all four links and counts both programs");
        Check(m.ReadMemory(1).All(b=>b==0)&&m.ReadMemory(4).All(b=>b==0),"Publication resets target RAM; no fork observations/reward imported");
        Check(Json(m.CaptureCommunicationSnapshot())==Json(restored.CaptureCommunicationSnapshot())&&Json(m.ReadCircuitAudit())==Json(restored.ReadCircuitAudit()),"Restored staging yields exact committed state and audit");
        var cases=new List<object>();ushort correlation=0;var correct=0;
        foreach(var inputs in new[]{new byte[]{0,128},new byte[]{1,127,129,255}}) foreach(var a in inputs) foreach(var b in inputs)
        {
            correlation++;var tick=m.CurrentTick;Check(m.BeginOutputObservation(correlation),"Output row reserved");
            Check(m.Environment.ScheduleV3(0,a,correlation,tick+1,tick+8)&&m.Environment.ScheduleV3(2,b,correlation,tick+2,tick+8),"Published circuit input queued");
            m.RunUntil(tick+9);var actual=m.ReadOutputObservations(correlation);var total=(a>127?1:0)+(b>127?1:0);
            Check(JointOutputEvaluator.IsCorrect(actual,correlation,[1,4],[(byte)(total%2),(byte)(total/2)]),"Published joint reference case");correct++;
            cases.Add(new{Correlation=correlation,A=a,B=b,Actual=actual});
        }
        Check(correct==20,"Published reference 4/4 training and 16/16 held-out");
        m.ClearOutputObservations();var start=m.CurrentTick;
        foreach(ushort c in new ushort[]{101,102})Check(m.BeginOutputObservation(c),"Overlap row reserved");
        Check(m.Environment.ScheduleV3(0,128,101,start+1,start+10)&&m.Environment.ScheduleV3(0,0,102,start+2,start+10)&&
            m.Environment.ScheduleV3(2,0,102,start+3,start+10)&&m.Environment.ScheduleV3(2,128,101,start+4,start+10),"Reverse-completing overlaps queued");
        m.RunUntil(start+11);
        Check(JointOutputEvaluator.IsCorrect(m.ReadOutputObservations(101),101,[1,4],[0,1])&&JointOutputEvaluator.IsCorrect(m.ReadOutputObservations(102),102,[1,4],[0,0]),"Published endpoints handle reversed concurrent completion");
        return new { Correct=correct,Cases=cases,Final=m.CaptureCommunicationSnapshot(),Publication=m.CapturePublicationSnapshot(),Transactions=m.ReadCircuitAudit(),Audit=m.ReadAudit() };
    }

    private static object[] Controls()
    {
        var records=new List<object>();
        void Unchanged(NeuralMachine m,string before,string name){Check(Circuit(m)==before,name);records.Add(new{Name=name,Publication=m.CapturePublicationSnapshot(),Audit=m.ReadCircuitAudit()});}
        var noTrial=Create();var initial=Circuit(noTrial);Prepare(noTrial);Activate(noTrial,4);
        Check(noTrial.ReadMemory(3)[250]==0,"Commit without trial rejected");Unchanged(noTrial,initial,"No partial publication without trial");
        var abort=Create();initial=Circuit(abort);Prepare(abort);Activate(abort,3);Activate(abort,5);Activate(abort,4);
        Check(abort.ReadMemory(3)[250]==0&&abort.CapturePublicationSnapshot().Authors.Length==0,"Abort removes proposal and slots");Unchanged(abort,initial,"Abort restores exact live base");
        var partial=Create();initial=Circuit(partial);Activate(partial,0);Activate(partial,2);Activate(partial,4);
        Check(partial.ReadMemory(3)[248]==0&&partial.ReadMemory(3)[250]==0&&partial.CapturePublicationSnapshot().Authors.Length==0,"Incomplete set fails closed and clears stale slots");Unchanged(partial,initial,"Missing program never partially publishes");
        var invalid=Create(second:[255]);initial=Circuit(invalid);Activate(invalid,0);Activate(invalid,1);
        Check(invalid.ReadMemory(3)[248]==0&&invalid.CapturePublicationSnapshot().Authors.Length==0,"Invalid second bytecode clears both slots");Unchanged(invalid,initial,"Invalid second program preserves both originals");
        var duplicate=Create(secondTarget:1);initial=Circuit(duplicate);Activate(duplicate,0);Activate(duplicate,1);
        Check(duplicate.ReadMemory(3)[248]==0&&duplicate.CapturePublicationSnapshot().Authors.Length==0,"Duplicate staged target rejected");Unchanged(duplicate,initial,"Duplicate target preserves live state");
        foreach(var limits in new[]{Limits with{MaximumStagedPrograms=1},Limits with{MaximumStagedBytes=263},Limits with{MaximumMemoryBytes=1}})
        {
            var bounded=Create(limits);initial=Circuit(bounded);Activate(bounded,0);Activate(bounded,1);Activate(bounded,2);Activate(bounded,4);
            Check(bounded.ReadMemory(3)[250]==0&&bounded.CapturePublicationSnapshot().Authors.Length==0,"Staging count/byte/memory budget fails closed");Unchanged(bounded,initial,"Bounded failure preserves live state");
        }
        foreach(var descriptor in new byte[][]{[2,1,4,0,1,2,4,2,1,1,0],[2,1,4,0,1,2,4,2,1,5,0],[2,1,4,0,1,2,4,2,1,4,1,0,1,1],[2,1,4,0,1,2,4,2,1,4,1,0,5,255],[3,1,4,0,1,2,4,2,1,4,0]})
        {
            var malformed=Create(descriptor:descriptor);initial=Circuit(malformed);Activate(malformed,0);Activate(malformed,1);Activate(malformed,2);Activate(malformed,4);
            Check(malformed.ReadMemory(3)[248]==0&&malformed.ReadMemory(3)[250]==0&&malformed.CapturePublicationSnapshot().Authors.Length==0,"Malformed targets/edges/version rejected");Unchanged(malformed,initial,"Malformed descriptor preserves exact circuit");
        }
        var fault=Create(second:new BytecodeAssembler().Assemble("again: JMP again"));initial=Circuit(fault);Prepare(fault);Activate(fault,3);Activate(fault,4);
        Check(fault.ReadMemory(3)[249]==0&&fault.ReadMemory(3)[250]==0&&fault.ReadMemory(3).AsSpan(200,44).ToArray().All(b=>b==0),"Second program VM fault prevents whole publication and clears feedback");Unchanged(fault,initial,"Faulted second endpoint cannot publish first endpoint");
        var budget=Create(Limits with{MaximumInstructions=1});initial=Circuit(budget);Prepare(budget);Activate(budget,3);Activate(budget,4);
        Check(budget.ReadMemory(3)[249]==0&&budget.ReadMemory(3)[250]==0,"Joint trial instruction cap enforced");Unchanged(budget,initial,"Trial resource failure preserves both programs and links");
        var authorFault=Create();initial=Circuit(authorFault);Activate(authorFault,0);Activate(authorFault,6);
        Check(authorFault.CapturePublicationSnapshot().Authors.Length==0,"Author VM fault clears private staging");Unchanged(authorFault,initial,"Author fault has no partial publication");
        var stale=Create();initial=Circuit(stale);Prepare(stale);Activate(stale,3);stale.Environment.SetJointCircuitTraining(Training(true));Activate(stale,4);
        Check(stale.ReadMemory(3)[250]==0,"Changed training invalidates entire prepared trial");Unchanged(stale,initial,"Training conflict preserves live state");
        var conflict=Create(secondAuthor:true);Prepare(conflict);Activate(conflict,3);Prepare(conflict,5);Activate(conflict,3,5);Activate(conflict,4,5);var committed=Circuit(conflict);Activate(conflict,4);
        Check(conflict.ReadMemory(5)[250]==1&&conflict.ReadMemory(3)[250]==0,"Competing author: first commit wins, stale commit fails");Unchanged(conflict,committed,"Conflicting commit cannot undo newer whole program set");
        var queued=Create();Prepare(queued);Activate(queued,3);var tick=queued.CurrentTick;
        Check(queued.Environment.ScheduleV3(0,128,300,tick+5,tick+8),"Pending target input scheduled");initial=Circuit(queued);Activate(queued,4);
        Check(queued.ReadMemory(3)[250]==0,"Pending queue version invalidates proposal");Unchanged(queued,initial,"Pending-event conflict preserves queued input and both programs");
        var owners=Create(Limits with{MaximumOpenProposals=1},secondAuthor:true);Activate(owners,0);Activate(owners,0,5);
        Check(owners.ReadMemory(5)[248]==0&&owners.CapturePublicationSnapshot().Authors.Single().Author==3,"Bounded publication owners and staging isolation");
        var operations=Create(Limits with{MaximumCandidates=1});Activate(operations,0);Activate(operations,5);Activate(operations,0);Activate(operations,5);Activate(operations,0);
        Check(operations.ReadMemory(3)[248]==0&&operations.CapturePublicationSnapshot().StageOperations==2,"Stage operation lifetime budget bounded independently of abort");
        var restage=Create();initial=Circuit(restage);Prepare(restage);Activate(restage,3);Activate(restage,0);Activate(restage,4);
        Check(restage.ReadMemory(3)[250]==0,"Restaging invalidates prepared proposal, cannot reuse previous trial");Unchanged(restage,initial,"Restaging fails closed");
        var cancelled=Create();initial=Circuit(cancelled);Prepare(cancelled);Activate(cancelled,3);
        using(var cancellation=new CancellationTokenSource()){cancellation.Cancel();try{cancelled.RunUntil(cancelled.CurrentTick,cancellation.Token);}catch(OperationCanceledException){}}
        Activate(cancelled,4);Check(cancelled.ReadMemory(3)[250]==0,"Cancellation discards prepared publication");Unchanged(cancelled,initial,"Cancellation preserves entire live circuit");
        var denied=Create(modify:false);initial=Circuit(denied);Activate(denied,0);Check(denied.ReadMemory(3)[248]==0,"Disabled code modification rejects stage");Unchanged(denied,initial,"Permission failure preserves both targets");
        var disabled=Create(Limits with{MultiProgramVersion=0,MaximumStagedPrograms=0,MaximumStagedBytes=0});Activate(disabled,0);
        Check(disabled.ReadMemory(3)[248]==0,"Multi-program descriptor explicitly opt-in");
        var immutable=Create();Prepare(immutable);Activate(immutable,3);Activate(immutable,7);Activate(immutable,4);
        Check(immutable.ReadMemory(3)[250]==1&&immutable.ReadProgram(1).SequenceEqual(Witness(false))&&immutable.ReadProgram(4).SequenceEqual(Witness(true)),"Prepared program copies cannot alias mutable author RAM or current STAGE buffer");
        var boundaryCode=Enumerable.Repeat((byte)OpCode.Nop,254).Append((byte)OpCode.Halt).ToArray();
        var boundary=Create(Limits with{MaximumStagedBytes=510},first:boundaryCode,second:boundaryCode);Activate(boundary,0);Activate(boundary,1);
        Check(boundary.ReadMemory(3)[248]==1&&boundary.CapturePublicationSnapshot().Authors.Single().Programs.Sum(p=>p.CodeHex.Length/2)==510,"Two full 255-byte STAGE frames retained without RAM expansion");
        Activate(boundary,5);Check(boundary.CapturePublicationSnapshot().Authors.Length==0,"Abort frees maximum-sized staging bank");
        var noFeedback=Create(Limits with{FeedbackEnabled=false});var altered=Create(Limits with{FeedbackEnabled=false});
        altered.Environment.SetJointCircuitTraining(Training(true));Prepare(noFeedback);Prepare(altered);Activate(noFeedback,3);Activate(altered,3);
        Check(noFeedback.ReadCircuitAudit()[0].TrainingScore!=altered.ReadCircuitAudit()[0].TrainingScore&&noFeedback.ReadMemory(3).SequenceEqual(altered.ReadMemory(3)),"Private expected labels do not leak through multi-program feedback-disabled RAM");
        var pending=Create();Prepare(pending);Activate(pending,3);Activate(pending,4);Activate(pending,0);Activate(pending,1);
        var pendingTick=pending.CurrentTick;Check(pending.Environment.ScheduleV3(0,128,500,pendingTick+1,pendingTick+20),"Pending incomplete correlation queued");pending.RunUntil(pendingTick+2);
        initial=Circuit(pending);Activate(pending,2);Check(pending.ReadMemory(3)[248]==0,"Prepare rejects incomplete receiving correlation state");Unchanged(pending,initial,"Pending correlation rejected without loss or publication");
        var repeated=Create();Prepare(repeated);Activate(repeated,3);Activate(repeated,3);Activate(repeated,4);
        Check(repeated.ReadMemory(3)[249]==0&&repeated.ReadMemory(3)[250]==1,"Trial is single-use; redundant trial cannot recompute or change immutable successful result");
        var published=Circuit(repeated);Activate(repeated,4);Check(repeated.ReadMemory(3)[250]==0,"Commit is single-use");Unchanged(repeated,published,"Repeated commit leaves published circuit unchanged");
        var incorrect=Create(second:Witness(false));Prepare(incorrect);Activate(incorrect,3);
        Check(incorrect.ReadMemory(3)[249]==1&&incorrect.ReadMemory(3)[251]<4,"Execution-valid incorrect circuit remains distinct from fitness");
        Activate(incorrect,4);Check(incorrect.ReadMemory(3)[250]==1,"Commit validity retains historical execution semantics");
        return records.ToArray();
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

}
