using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;

var checks = new List<string>(); var evidence = new List<object>();
var process = Process.GetCurrentProcess(); var cpu = process.TotalProcessorTime; var allocations = GC.GetTotalAllocatedBytes(true);
void Check(bool value, string name) { if (!value) throw new InvalidOperationException(name); checks.Add(name); }
string Json(object value) => JsonSerializer.Serialize(value);
string Hash(byte[] value) => Convert.ToHexString(SHA256.HashData(value));
void Training(NeuralMachine m) => m.Environment.SetJointCircuitTraining(
    (from x in new byte[]{0,1} from y in new byte[]{0,1} select new JointCircuitTrainingCase([new(0,x),new(2,y)],[0,0])).ToArray());
NeuralMachine Fixture(byte[] code)
{
    var m = new NeuralMachine(Experiment006CircuitFixture.Options with { CorrelationProtocolVersion = 3 });
    var sensor = new BytecodeAssembler().Assemble(Experiment006SynthesisScaffold.Sensor);
    foreach (var id in new[]{0,2}) m.Core.InstallProgram(id,sensor,true,"neutral engineering input");
    foreach (var id in new[]{1,4}) m.Core.InstallProgram(id,[(byte)OpCode.Halt],true,"neutral endpoint");
    m.Core.InstallProgram(3,code,true,"explicit neutral archive fixture, not synthesis");
    foreach(var source in new[]{0,2}) foreach(var target in new[]{1,4}) m.Core.Connect(source,target,1);
    m.Core.ConfigureOutputObservation(new(){Endpoints=[1,4],Capacity=32});
    foreach(var id in new[]{0,2,3}) m.Core.ConfigureCorrelationReceiver(new(){Target=id,Sources=[255],Capacity=3,ScratchLength=id==3?0:8});
    foreach(var id in new[]{1,4}) m.Core.ConfigureCorrelationReceiver(new(){Target=id,Sources=[0,2],Capacity=3});
    m.Core.ConfigureCircuitTrials(new(){ContractVersion=4,OutputEndpoints=[1,4],OutputNeuron=1,BehaviorVersion=2,BehaviorAddress=200,BehaviorCapacity=4,
        FeedbackEnabled=false,TraceIndirectWrites=true,MultiProgramVersion=1,MaximumStagedPrograms=2,MaximumStagedBytes=264,MaximumCandidates=256,MaximumInstructions=4096,MaximumAuditRecords=256});
    m.Core.Freeze(); Training(m); return m;
}
void Wake(NeuralMachine m,byte packet)
{
    var tick=m.CurrentTick; Check(m.Environment.ScheduleV3(3,packet,(ushort)(tick+1),tick+1,tick+2),"advice accepted as ordinary bounded spike"); m.RunUntil(tick+3);
    Check(m.GetStatistics().Faults==0,"fixture VM has no faults");
}
void StepWithProvenance(Experiment007FC1Session session,string policy)
{
    var m=session.Machine;var before=m.ReadMemory(3);var tick=m.CurrentTick;var instructions=m.GetStatistics().ExecutedInstructions;
    session.Step();var ram=m.ReadMemory(3);var attempt=m.ReadCircuitAudit().Last();var genome=ram.AsSpan(138,6).ToArray();
    var parentStart=ram[153]==0?171:188;var donorStart=ram[154]==0?171:188;var endpoint=ram[155]/3;
    if(ram[152]==3)
    {
        var expected=before.AsSpan(parentStart,6).ToArray();before.AsSpan(donorStart+3*endpoint,3).CopyTo(expected.AsSpan(3*endpoint));
        Check(expected.SequenceEqual(genome),"production whole-endpoint donor provenance "+policy+"/"+attempt.Number);
    }
    var writes=m.ReadAudit().Where(a=>a.Tick>tick&&a.Actor==3&&a.Operation=="ram-write").ToArray();
    foreach(var program in attempt.Programs!)
    {
        var pos=program.Target==1?0:3;
        Check(program.Sha256==Hash(Experiment006DGrammar.Program(genome[pos],genome[pos+1],genome[pos+2])),"production exact VM child "+policy+"/"+attempt.Number+"/"+program.Target);
    }
    evidence.Add(new {Kind="vm-child",Policy=policy,Candidate=attempt.Number,Operator=ram[152],ParentSlot=ram[153],DonorSlot=ram[154],
        ParentIdentity=before[ram[153]==0?186:247]|before[ram[153]==0?187:248]<<8,DonorIdentity=before[ram[154]==0?186:247]|before[ram[154]==0?187:248]<<8,
        SelectedEndpoint=endpoint==0?1:4,Genome=genome,ByteWrites=writes,StagedPrograms=attempt.Programs,TrialValid=attempt.ExecutionValid,Reward=attempt.ExposedScore,
        Commit=attempt.Committed,InstalledHashes=new[]{Hash(m.ReadProgram(1)),Hash(m.ReadProgram(4))},VmInstructions=m.GetStatistics().ExecutedInstructions-instructions});
}

var first = new GlialDomain(0,1); var second = new GlialDomain(1,4);
var input = new GlialObservation(1,1,true,true,0x01020304,1,1,0);
var traceA = first.Update(input); var traceB = second.Update(input with { Endpoint=4,Candidate=2,ChangedEndpoints=2,Behavior=0x04030201 });
Check(traceA.Signal.Protect && traceB.Signal.Protect,"two independent endpoint identities receive conditional traces");
Check(first.Snapshot().Length==16 && second.Snapshot().Length==16,"exact 16-byte cell state");
var beforeLocal=first.Snapshot();
try { first.Update(input with { Endpoint=4 }); throw new Exception("nonlocal accepted"); } catch(ArgumentException) { }
Check(first.Snapshot().SequenceEqual(beforeLocal),"nonlocal input cannot change state");
var missing=new GlialDomain(0,1).Update(input with { Ready=false });
var both=new GlialDomain(0,1).Update(input with { ChangedEndpoints=3 });
var sparse=new GlialDomain(0,1).Update(input with { AggregateReward=0 });
Check(!missing.Signal.Protect && !both.Signal.Protect && !sparse.Signal.Protect,"missing outputs, simultaneous edits and sparse zero reward give no conditional protection");
Check(!new GlialDomain(0,1).Update(input,zeroEligibility:true).Signal.Protect,"zero eligibility negative control");
Check(!new GlialDomain(0,1).Update(input,activityOnly:true).Signal.Protect,"activity alone does not protect every active or novel candidate");
Check(!new GlialDomain(0,1).Update(input with { Active=false }).Signal.Protect,"reward without local association cannot protect");
var restored=GlialDomain.Restore(first.Snapshot());
for(ushort id=3;id<=12;id++)
{
    var next=input with { Candidate=id,Active=false,Ready=false };
    var a=first.Update(next); var b=restored.Update(next); Check(Json(a)==Json(b),"cell exact snapshot continuation "+id); evidence.Add(a);
}
Check(!first.Update(input with { Candidate=13,Active=false,Ready=false }).Signal.Protect,"protection expires without supporting evidence");
var noDecay=new GlialDomain(0,1); noDecay.Update(input);
GlialTransition? final=null;
for(ushort id=2;id<=10;id++) final=noDecay.Update(input with { Candidate=id,Active=false,Ready=false },disableDecay:true);
Check(!final!.Signal.Protect,"hard expiry survives disabled-decay ablation");
Check(typeof(GlialDomain).GetFields(System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).All(f=>f.FieldType==typeof(byte[])),"cell holds only its fixed state and has no machine or program reference");
evidence.Add(traceA); evidence.Add(traceB);
Check(traceA.Signal.EncodeForArchive(3,3,2,2)==0,"evicted identity cannot protect reused archive slot");
Check(traceA.Signal.EncodeForArchive(3,1,2,2)==1,"matching archive birth receives advice");
Check((traceA.Signal.EncodeForArchive(3,1,2,2)|traceA.Signal.EncodeForArchive(3,1,2,2))==1,"two endpoint leases in one entry require no extra archive slot");

var code=Experiment007FC1MechanismFixture.Compile();
var active=Fixture(code); var neutral=Fixture(code); var replay=Fixture(code);
byte packet=(byte)((traceA.Signal.Protect?1:0)|(traceB.Signal.Protect?2:0));
Wake(active,packet); Wake(neutral,0); Wake(replay,packet);
var ar=active.ReadMemory(3); var nr=neutral.ReadMemory(3);
Check(ar[186]==1 && ar[247]==2 && nr[186]==3,"active advice retains both identities; clearing it changes VM eviction");
Check(ar.AsSpan(138,6).SequenceEqual(new byte[]{1,0,0,2,0,0}),"VM child combines whole endpoint from A with whole endpoint from B");
Check(nr.AsSpan(138,6).SequenceEqual(new byte[]{3,0,0,2,0,0}),"cleared-signal counterfactual changes future child");
var attempt=active.ReadCircuitAudit().Single();
foreach(var program in attempt.Programs!)
{
    var start=program.Target==1?138:141;
    var expected=Experiment006DGrammar.Program(ar[start],ar[start+1],ar[start+2]);
    Check(program.Sha256==Hash(expected),"VM staged bytes match independent canonical decoder for endpoint "+program.Target);
    Check(Hash(active.ReadProgram(program.Target))==(attempt.Committed?program.Sha256:Hash([(byte)OpCode.Halt])),"publication follows the atomic transaction outcome");
}
Check(Json(active.CaptureCommunicationSnapshot())==Json(replay.CaptureCommunicationSnapshot()),"neutral mechanism exact replay including VM state");
Check(Json(active.ReadAudit())==Json(replay.ReadAudit()),"neutral mechanism exact audit replay");
var firstProtected=Fixture(code);Wake(firstProtected,1);
Check(firstProtected.ReadMemory(3)[186]==1 && firstProtected.ReadMemory(3)[247]==3,"single protected entry redirects eviction deterministically");
var represented=Fixture(Experiment007FC1MechanismFixture.Compile(representedComponents:true));Wake(represented,0);
Check(represented.ReadMemory(3)[186]==1 && represented.ReadMemory(3)[247]==2,"endpoint-only admission preserves components already represented across two records");
foreach(var p in new[]{Experiment007EPolicy.Fitness,Experiment007EPolicy.Behavior})
{
    var lower=Fixture(Experiment007FC1MechanismFixture.Compile(p));Wake(lower,0);
    var advised=Fixture(Experiment007FC1MechanismFixture.Compile(p));Wake(advised,4);
    Check(lower.ReadMemory(3)[186]==1 && advised.ReadMemory(3)[186]==3,"current identity advice can change lower-score admission "+p);
}
evidence.Add(new { Kind="neutral-mechanism-not-autonomous-synthesis",Packet=packet,Parents=new[]{1,2},Genome=ar.AsSpan(138,6).ToArray(),Attempt=attempt,
    Audit=active.ReadAudit(),Installed=new[]{Hash(active.ReadProgram(1)),Hash(active.ReadProgram(4))},ClearedGenome=nr.AsSpan(138,6).ToArray(),VmInstructions=active.GetStatistics().ExecutedInstructions });

foreach(var policy in new[]{Experiment007EPolicy.Recency,Experiment007EPolicy.Fitness,Experiment007EPolicy.Behavior})
{
    var compiled=Experiment007FC1Scaffold.Compile(policy,12345);
    Check(compiled.Length<=4096,"policy byte limit "+policy+" "+compiled.Length);
    var bMachine=Experiment007FC1Network.Create(policy,12345,feedbackEnabled:false,publicationEnabled:false);
    var dMachine=Experiment007FC1Network.Create(policy,12345,feedbackEnabled:false,publicationEnabled:false);
    Training(bMachine);Training(dMachine);
    var b=new Experiment007FC1Session(bMachine,GlialMode.EndpointOnly); var d=new Experiment007FC1Session(dMachine,GlialMode.Sham);
    for(var i=0;i<24;i++){StepWithProvenance(b,policy.ToString());d.Step();}
    Check(bMachine.ReadMemory(3).SequenceEqual(dMachine.ReadMemory(3)),"B/D candidate and archive decisions identical "+policy);
    Check(Json(bMachine.ReadAudit())==Json(dMachine.ReadAudit()),"B/D computational traces identical "+policy);
    Check(d.RegulatoryUpdates==48 && b.RegulatoryUpdates==0,"sham executes both cells with no retention influence "+policy);
    var checkpoint=d.CaptureCheckpoint();var copy=checkpoint();d.Step();copy.Step();
    Check(Json(d.ReadAudit())==Json(copy.ReadAudit()) && Json(d.Machine.CaptureCommunicationSnapshot())==Json(copy.Machine.CaptureCommunicationSnapshot()),"session checkpoint includes exact glial continuation "+policy);
    StepWithProvenance(b,policy.ToString());
    for(var i=25;i<256;i++){StepWithProvenance(b,policy.ToString());d.Step();}
    Check(bMachine.ReadMemory(3)[136]==1 && bMachine.ReadMemory(3)[134]==1,"256 complete attempts and exhaustion "+policy);
    Check(bMachine.ReadMemory(3).SequenceEqual(dMachine.ReadMemory(3)) && Json(bMachine.ReadAudit())==Json(dMachine.ReadAudit()),"full-budget matched B/D replay "+policy);
    Check(d.RegulatoryUpdates==512,"bounded two-cell audit reaches exactly 512 transitions "+policy);
    d.Step();Check(d.RegulatoryUpdates==512,"exhausted session performs no further updates "+policy);
    Experiment007EValidation.Verify(bMachine);
    evidence.Add(new {Policy=policy.ToString(),CodeBytes=compiled.Length,VmInstructions=bMachine.GetStatistics().ExecutedInstructions,GlialUpdates=d.RegulatoryUpdates,GlialTrace=d.ReadAudit()});
}

var cMachine=Experiment007FC1Network.Create(Experiment007EPolicy.Recency,12345,feedbackEnabled:false,publicationEnabled:false);Training(cMachine);
var c=new Experiment007FC1Session(cMachine,GlialMode.Active);
for(var i=0;i<16;i++)c.Step();
Check(c.RegulatoryUpdates==32 && c.ReadAudit().All(t=>!t.Signal.Protect),"active cells execute without inventing reward under disabled feedback");
foreach(var transition in c.ReadAudit())
{
    var rebuilt=GlialDomain.Restore(Convert.FromHexString(transition.Before)).Update(transition.Input);
    Check(rebuilt.After==transition.After && rebuilt.Signal==transition.Signal && rebuilt.Reason==transition.Reason,"independent transition reconstruction");
}
evidence.Add(new{Kind="active-no-feedback",Trace=c.ReadAudit()});
Training(cMachine);
try{c.Step();throw new Exception("changed reference accepted");}catch(InvalidOperationException ex){Check(ex.Message.StartsWith("Training conditions changed"),"changed input context cannot reuse archived reference credit");}
var original=Experiment007FC1Session.Create(GlialMode.Original,Experiment007EPolicy.Recency,12345,feedbackEnabled:false,publicationEnabled:false);Training(original.Machine);
var originalPlain=Experiment007FANetwork.Create(Experiment007EPolicy.Recency,12345,feedbackEnabled:false,publicationEnabled:false);Training(originalPlain);
for(var i=0;i<16;i++){original.Step();Experiment007DRunner.Run(originalPlain,1);}
Check(Json(original.Machine.ReadAudit())==Json(originalPlain.ReadAudit())&&original.Machine.ReadMemory(3).SequenceEqual(originalPlain.ReadMemory(3)),"control A remains exactly the historical whole-pair implementation");
var privateA=Experiment007FC1Session.Create(GlialMode.Active,Experiment007EPolicy.Recency,1,feedbackEnabled:false,publicationEnabled:false);
var privateB=Experiment007FC1Session.Create(GlialMode.Active,Experiment007EPolicy.Recency,1,feedbackEnabled:false,publicationEnabled:false);
Training(privateA.Machine);
privateB.Machine.Environment.SetJointCircuitTraining((from x in new byte[]{0,1} from y in new byte[]{0,1} select new JointCircuitTrainingCase([new(0,x),new(2,y)],[1,1])).ToArray());
for(var i=0;i<8;i++){privateA.Step();privateB.Step();}
Check(Json(privateA.ReadAudit())==Json(privateB.ReadAudit())&&privateA.Machine.ReadMemory(3).SequenceEqual(privateB.Machine.ReadMemory(3)),"private-label counterfactual cannot alter glial state or decisions under identical permitted feedback");
foreach(var condition in new[]{"no-recombination","no-code"})
{
    var machine=Experiment007FC1Network.Create(Experiment007EPolicy.Recency,12345,condition,feedbackEnabled:false,editingEnabled:condition!="no-code",publicationEnabled:false);Training(machine);
    var session=new Experiment007FC1Session(machine,GlialMode.Active);
    for(var i=0;i<8;i++){session.Step();if(condition=="no-recombination")Check(machine.ReadMemory(3)[152]!=3,"disabled endpoint recombination");}
    Check(machine.ReadProgram(1).SequenceEqual(new byte[]{(byte)OpCode.Halt})&&machine.ReadProgram(4).SequenceEqual(new byte[]{(byte)OpCode.Halt}),"negative control does not install programs "+condition);
}

var output=args.Length==1?args[0]:null;
var result=new {Status="MECHANICS_TESTS_PASS_NOT_FULL_ACCEPTANCE",Checks=checks,GlialCellBytes=48,NeuronRamBytes=2048,
    AdditionalModeledSchedulerBytes=Experiment007FC1Session.AdditionalModeledSchedulerBytes,AdditionalModeledAuditBytes=Experiment007FC1Session.AdditionalModeledAuditBytes,
    CpuMilliseconds=(process.TotalProcessorTime-cpu).TotalMilliseconds,ClrAllocatedBytes=GC.GetTotalAllocatedBytes(true)-allocations,PeakWorkingSetBytes=process.PeakWorkingSet64,
    GLIAL_SYNTHESIS_ADVANTAGE="NOT_RUN",CROSS_TASK_LEARNING_ADVANTAGE="NOT_RUN",META_LEARNING="NOT_DEMONSTRATED",AUTONOMOUS_TOPOLOGY_DISCOVERY="NOT_TESTED"};
if(output!=null)
{
    Directory.CreateDirectory(output);
    using(var stream=new FileStream(Path.Combine(output,"results.json"),FileMode.CreateNew))JsonSerializer.Serialize(stream,result,new JsonSerializerOptions{WriteIndented=true});
    using var raw=new FileStream(Path.Combine(output,"traces.json.gz"),FileMode.CreateNew);using var gzip=new GZipStream(raw,CompressionLevel.SmallestSize);JsonSerializer.Serialize(gzip,evidence);
}
Console.WriteLine($"MECHANICS_TESTS_PASS_NOT_FULL_ACCEPTANCE checks={checks.Count}; CPU ms={result.CpuMilliseconds}; peak bytes={result.PeakWorkingSetBytes}");
