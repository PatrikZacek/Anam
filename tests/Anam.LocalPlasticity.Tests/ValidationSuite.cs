using System.IO.Compression;
using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;
namespace Anam.LocalPlasticity.Tests;
/// <summary>Reproducible engineering assertions and streamed deterministic evidence; no scientific 008-B runs.</summary>
public static class ValidationSuite
{
    private static Utf8JsonWriter _trace = null!;
    private static readonly List<object> Results = [];
    private static int _failures;
    private static readonly List<object> Summaries = [];
    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    private static void Throws(Action action) { try { action(); } catch (Exception e) when (e is InvalidOperationException or ArgumentException or FormatException or OperationCanceledException) { return; } throw new Exception("Expected rejection"); }
    private static string State(NeuralMachine m) => JsonSerializer.Serialize(new { Protocol=m.CaptureProtocolSnapshot(), Local=m.ReadLocalPlasticityState(), Audit=m.ReadAudit() });
    private static void Trace(string name, NeuralMachine m) { Summaries.Add(new { name, statistics=m.GetStatistics(), auditRecords=m.ReadAudit().Count, changedCommits=m.ReadAudit().Count(a=>a.Operation=="commit" && a.Success && a.Before!=a.After), synapseRequests=m.ReadAudit().Count(a=>a.Origin=="Neuron" && a.Operation.StartsWith("link-")), buffers=m.CaptureSnapshot().Neurons.Select(n=>new { n.Id, activeBytes=n.Program.Length/2, candidateBytes=(n.Candidate?.Length??0)/2, savedBytes=(n.SavedProgram?.Length??0)/2 }).ToArray() }); _trace.WriteStartObject(); _trace.WriteString("name",name); _trace.WritePropertyName("protocol"); JsonSerializer.Serialize(_trace,m.CaptureProtocolSnapshot()); _trace.WritePropertyName("local"); JsonSerializer.Serialize(_trace,m.ReadLocalPlasticityState()); _trace.WritePropertyName("audit"); JsonSerializer.Serialize(_trace,m.ReadAudit()); _trace.WriteEndObject(); _trace.Flush(); }
    private static void Test(string name, Action action) { try { action(); Results.Add(new { name, status="PASS" }); } catch(Exception e) { _failures++; Results.Add(new { name, status="FAIL", error=e.ToString() }); } }
    private static void Input(NeuralMachine m,int target,byte value,long tick) => Experiment008ANetwork.Input(m,target,value,tick);
    private static void Send(NeuralMachine m,int target,byte value) { long t=m.CurrentTick+1; Input(m,target,value,t); m.RunUntil(t+3); }
    private static NeuralMachine Single(byte[] code,int[] mutable,bool codeEnabled=true,bool synapses=false,int maximum=128)
    {
        var m=Experiment008ANetwork.Bare(); m.Core.InstallProgram(3,code,true); m.Core.InstallProgram(5,Experiment008APrograms.Readout(),true);
        m.Core.Connect(3,5,1); m.Core.ConfigureLocalPlasticity(new() {Owner=3,MutableBytes=mutable,OutgoingTargets=[5],CodeEnabled=codeEnabled,SynapsesEnabled=synapses,MaximumCommits=maximum}); m.Core.Freeze(); return m;
    }
    private static int Probe(NeuralMachine m,int cue) => Experiment008ANetwork.Probe(m,cue);
    /// <summary>Writes only into a new output directory; exits nonzero on any failed assertion.</summary>
    public static int Run(string[] args)
    {
        if(args.Length!=1 || Directory.Exists(args[0])) { Console.Error.WriteLine("Supply a NEW output directory; overwrite is forbidden."); return 2; }
        Directory.CreateDirectory(args[0]);
        using var file=new FileStream(Path.Combine(args[0],"traces.json.gz"),FileMode.CreateNew);
        using var gzip=new GZipStream(file,CompressionLevel.Optimal);
        using var writer=new Utf8JsonWriter(gzip); _trace=writer; writer.WriteStartArray();
        Test("004-self-commit-RAM-and-safe-boundary",()=> {
            var m=Single(Experiment008APrograms.Structural(),[5]); Send(m,3,10); Check(m.ReadMemory(3)[0]==13,"initial ADD");
            Send(m,3,10); Check(m.ReadMemory(3)[0]==13 && m.ReadMemory(3)[1]==2,"RAM survives commit; old activation result");
            Check(m.ReadProgram(3)[5]==(byte)OpCode.Subtract,"exact opcode byte"); Send(m,3,10); Check(m.ReadMemory(3)[0]==7,"new opcode executed");
            Check(m.ReadAudit().Any(a=>a.Operation=="instruction" && a.InstructionOffset==5 && a.Before==((byte)OpCode.Subtract).ToString()),"executed structural evidence"); Trace("structural",m);
        });
        Test("A-common-checkpoint-history-retention-reversal",()=> {
            var original=Single(Experiment008APrograms.Homeostasis(),[2]);var checkpoint=original.CaptureCheckpoint();var high=checkpoint.Restore();var low=checkpoint.Restore();
            for(int t=1;t<=64;t++){ if(t%4!=0) Input(high,3,9,t); else {Input(high,3,0,t);Input(low,3,0,t);} high.RunUntil(t);low.RunUntil(t); }
            high.RunUntil(67);low.RunUntil(67); Check(high.ReadProgram(3)[2]==5 && low.ReadProgram(3)[2]==1,"bounded homeostasis history");
            var h=high.CreateLocalIntervention(clearState:true);var l=low.CreateLocalIntervention(clearState:true);Send(h,3,3);Send(l,3,3);Check(h.ReadMemory(5)[1]==0 && l.ReadMemory(5)[1]==1,"code retention after full RAM reset");
            for(int t=68;t<=131;t++){if(t%4==0)Input(high,3,0,t);high.RunUntil(t);}Check(high.ReadProgram(3)[2]<5,"reversible excitability");Trace("A-high",high);Trace("A-low",low);Trace("A-diagnostic-high",h);Trace("A-diagnostic-low",l);
        });
        Test("B-paired-unpaired-reversal-and-two-owners",()=> {
            var m=Experiment008ANetwork.Create(); var u=Experiment008ANetwork.Create();Experiment008ANetwork.Expose(m,"paired");Experiment008ANetwork.Expose(u,"unpaired");
            Check(m.ReadMemory(3)[1]==4 && m.ReadMemory(4)[1]==0,"independent owner histories");Check(u.ReadMemory(3)[1]==0 && u.ReadMemory(4)[1]==0,"temporal control");
            var inputs=m.ReadAudit().Where(a=>a.Operation=="input-v2").ToArray();var controlInputs=u.ReadAudit().Where(a=>a.Operation=="input-v2").ToArray();Check(inputs.Length==152 && controlInputs.Length==152,"matched exposure counts including all clocks");foreach(int target in new[]{0,1,2,3,4})Check(inputs.Count(a=>a.Target==target)==controlInputs.Count(a=>a.Target==target),"matched per-port event counts");
            Check(Probe(m,0)==1 && Probe(m,1)==0 && Probe(u,0)==0,"pre-outcome cue-only response");Trace("B-paired",m);Trace("B-unpaired",u);
            Experiment008ANetwork.Expose(m,"reversed");Check(m.ReadMemory(3)[1]==0 && m.ReadMemory(4)[1]==4,"relation reverses without reset");Check(Probe(m,0)==0 && Probe(m,1)==1,"response reversal");
            Check(new[]{3,4}.All(id=>m.ReadAudit().Any(a=>a.Actor==id && a.Operation=="commit" && a.Success && a.Before!=a.After)),"both neurons self-adapt");Trace("B-reversed",m);
        });
        Test("S0-SS-SC-SSC-same-physical-model",()=> {
            foreach(var control in new[]{"S0","SS","SC","SSC"}) {var m=Experiment008ANetwork.Create(control);Experiment008ANetwork.Expose(m,"paired");
                Check(m.ReadMemory(3)[1]==4 && m.ReadMemory(4)[1]==0,"RAM must execute under denied code permission");
                Check((m.ReadProgram(3)[2]!=4)==control.Contains('C'),"code permission");Check(Probe(m,0)==(control.Contains('C')?1:0),"response control");
                Check(m.CaptureSnapshot().Synapses.Any(s=>s.Source==4 && s.Target==5)==(control=="S0"||control=="SC"),"synapse permission"); Trace(control,m); }
        });
        Test("synaptic-channel-independent-functional-effect",()=> {
            var code=Experiment008APrograms.Assemble("READ R0\nSEND R0\nCONST R1 5\nCONST R2 0\nLINK R1 R2\nHALT");var m=Single(code,[],false,true);Send(m,3,7);Check(m.ReadMemory(5)[1]==1,"first event traverses");Send(m,3,7);Check(m.ReadMemory(5)[1]==1,"closed link blocks unchanged code");Trace("synapse",m);
        });
        Test("causal-code-synapse-state-path-neuron-interventions",()=> {
            var m=Experiment008ANetwork.Create();var initial=m.CaptureSnapshot();var programs=initial.Neurons.Where(n=>n.Id is 3 or 4).ToDictionary(n=>n.Id,n=>Convert.FromHexString(n.Program));
            Experiment008ANetwork.Expose(m,"paired");string before=State(m);
            var state=m.CreateLocalIntervention(clearState:true);Check(Probe(state,0)==1,"fast reset retains code");
            var code=m.CreateLocalIntervention(programs:programs);Check(Probe(code,0)==0,"program reset removes response");
            var syn=m.CreateLocalIntervention(synapses:initial.Synapses);Check(Probe(syn,0)==1,"initial open link retains trained code response");
            var both=m.CreateLocalIntervention(programs:programs,synapses:initial.Synapses);Check(Probe(both,0)==0,"both reset");
            var cut=m.CreateLocalIntervention(cutSource:3);Check(Probe(cut,0)==0,"cut path");var removed=m.CreateLocalIntervention(removeNeuron:3);Check(Probe(removed,0)==0,"remove adapting owner");
            Check(State(m)==before,"diagnostics never mutate live state"); foreach(var pair in new[]{("reset-state",state),("reset-code",code),("reset-synapse",syn),("reset-both",both),("cut",cut),("remove",removed)})Trace(pair.Item1,pair.Item2);
        });
        Test("fixed-code-data-parameter-reference",()=> {
            var code=Experiment008ANetwork.Create("SC");var data=Experiment008ANetwork.Create("S0",true);var initial=data.ReadProgram(3);Experiment008ANetwork.Expose(code,"paired");Experiment008ANetwork.Expose(data,"paired");
            Check(data.ReadProgram(3).SequenceEqual(initial),"reference code fixed");Check(data.ReadMemory(3)[4]==code.ReadProgram(3)[2],"same threshold update");
            foreach(int cue in new[]{0,1}) {var d=data.CreateLocalIntervention(clearState:true,preservedMemoryAddresses:[4,5]);Send(d,cue,3);Check(d.ReadMemory(5)[1]==Probe(code,cue),"equivalent parameter response");Trace("reference-probe-"+cue,d);} Trace("reference-data",data);
        });
        Test("independent-local-oracle",()=> {
            var m=Experiment008ANetwork.Create();Experiment008ANetwork.Expose(m,"paired");
            foreach(int owner in new[]{3,4}) {int eligibility=0,score=0,window=0,cooldown=0,threshold=4;var audit=m.ReadAudit();
                foreach(var a in audit.Where(a=>a.Actor==owner && a.Operation=="local-before")) {
                    var fields=a.Detail.Split(';').Select(x=>x.Split('=')).ToDictionary(x=>x[0],x=>int.Parse(x[1]));int source=fields["source"];
                    if(source==255) {if(eligibility>0 && --eligibility==0)score=Math.Max(0,score-1);if(++window==4){window=0;if(cooldown>0)cooldown=0;else{cooldown=1;threshold=4-score;}}}
                    else if(source==2){if(eligibility>0){eligibility=0;score=Math.Min(4,score+1);}}
                    else eligibility=3;
                    var after=audit.First(x=>x.Actor==owner && x.Tick==a.Tick && x.Operation=="local-after");var ram=Convert.FromHexString(after.After);Check(ram[0]==eligibility&&ram[1]==score&&ram[2]==window&&ram[3]==cooldown,"independent arithmetic reconstruction");
                    foreach(var commit in audit.Where(x=>x.Actor==owner && x.Tick==a.Tick && x.Operation=="commit" && x.Success))Check(Convert.FromHexString(commit.After)[2]==threshold,"oracle every committed operand");
                }Check(m.ReadProgram(owner)[2]==threshold,"oracle threshold"); }
            Trace("oracle",m);
        });
        Test("renamed-neuron-IDs",()=> {int[] ids=[7,6,5,4,3,2,1,0];var m=Experiment008ANetwork.Create(ids:ids);Experiment008ANetwork.Expose(m,"paired",ids:ids);Check(m.ReadMemory(ids[3])[1]==4 && m.ReadMemory(ids[4])[1]==0,"ID invariant histories");Check(Experiment008ANetwork.Probe(m,ids[0],ids[5])==1,"ID invariant readout");var normal=Experiment008ANetwork.Create();Experiment008ANetwork.Expose(normal,"paired");foreach(int role in new[]{3,4}) { var expected=normal.ReadAudit().Where(a=>a.Actor==role && a.Operation=="local-after").Select(a=>(a.Tick,a.After));var actual=m.ReadAudit().Where(a=>a.Actor==ids[role] && a.Operation=="local-after").Select(a=>(a.Tick,a.After));Check(expected.SequenceEqual(actual),"renamed full local state trajectory");}Trace("renamed",m);});
        Test("checkpoint-pending-events-cancellation-and-diagnostics",()=> {
            var m=Experiment008ANetwork.Create();Input(m,0,3,1);var cp=m.CaptureCheckpoint();var restored=cp.Restore();
            var canceled=new CancellationToken(true);Throws(()=>m.RunUntil(1,canceled));Check(m.GetStatistics().DeliveredSpikes==0,"cancel boundary before dequeue");
            var a=cp.Restore();a.RunUntil(5);restored.RunUntil(5);Check(State(a)==State(restored),"pending exact replay");
            var continuation=a.CaptureCheckpoint().Restore();a.ReadMemory(3)[0]=255; a.ReadProgram(3)[0]=255;_ = a.ReadAudit();Experiment008ANetwork.Expose(a,"paired",2);Experiment008ANetwork.Expose(continuation,"paired",2);Check(State(a)==State(continuation),"readonly future trajectory");Trace("checkpoint",a);
        });
        Test("duplicate-expired-zero-and-silence",()=> {
            var m=Single(Experiment008APrograms.Relay(),[]);Input(m,3,0,1);Input(m,3,0,1);m.RunUntil(4);Check(m.ReadMemory(5)[1]==1 && m.ReadMemory(5)[0]==0,"zero arrives once");
            long delivered=m.GetStatistics().DeliveredSpikes;m.RunUntil(9);Check(m.GetStatistics().DeliveredSpikes==delivered,"silence has no activation");
            var e=Single(Experiment008APrograms.Relay(),[]);Check(e.Environment.ScheduleV2(3,1,1,1,1),"schedule expiry fixture");e.RunUntil(3);Check(e.ReadMemory(5)[1]==0,"forwarded expired spike rejected");Trace("duplicate-zero",m);Trace("expired",e);
        });
        Test("Core-freeze-and-configuration-copy",()=> {var m=Experiment008ANetwork.Create();Throws(()=>m.Core.Connect(3,6));Throws(()=>m.Core.InstallProgram(3,[13]));Throws(()=>m.Core.ConfigureLocalPlasticity(new(){Owner=3}));Throws(()=>m.Core.Stimulate(3,1));});
        Test("invalid-protected-forbidden-and-branch-candidates",()=> {
            foreach(var pair in new[]{(address:0,value:255),(address:0,value:(int)OpCode.Trial),(address:1,value:7),(address:99,value:1)}) {
                var code=Experiment008APrograms.Assemble($"CONST R0 9\nSTR 7 R0\nBEGIN\nCONST R0 {pair.value}\nPATCH {pair.address} R0\nCOMMIT R1\nHALT");var m=Single(code,[0]);Send(m,3,1);Check(m.ReadProgram(3).SequenceEqual(code)&&m.ReadMemory(3)[7]==9,"rejection preserves active code and earlier RAM writes");Trace("invalid-"+pair.address+"-"+pair.value,m);
            }
            Throws(()=>new BytecodeVerifier().Verify([(byte)OpCode.Jump,1,0,(byte)OpCode.Halt]));var big=Experiment008ANetwork.Bare();Throws(()=>big.Core.InstallProgram(0,new byte[4097]));
        });
        Test("forbidden-runtime-and-foreign-link-ownership",()=> {
            var m=Single(Experiment008APrograms.Assemble("CONST R0 6\nCONST R1 255\nLINK R0 R1\nRECRUIT R0\nHALT"),[],true,true);Send(m,3,1);Check(m.ReadProgram(6).Length==0 && !m.CaptureSnapshot().Synapses.Any(s=>s.Target==6),"foreign owner inaccessible");Check(m.GetStatistics().Faults==1,"forbidden opcode faults");Trace("ownership",m);
        });
        Test("commit-limit-retained-through-checkpoint",()=> {var m=Single(Experiment008APrograms.Assemble("CONST R0 1\nCONST R1 1\nADD R0 R1\nBEGIN\nPATCH 2 R0\nCOMMIT R7"),[2],maximum:1);Send(m,3,1);m=m.CaptureCheckpoint().Restore();Send(m,3,1);Check(m.ReadProgram(3)[2]==2 && m.GetStatistics().ProgramWrites==1,"commit count persistent");Trace("commit-limit",m);});
        Test("candidate-buffer-checkpoint",()=> {var m=Single(Experiment008APrograms.Assemble("BEGIN\nCONST R0 13\nPATCH 0 R0\nHALT"),[0]);Send(m,3,1);var c=m.CaptureCheckpoint().Restore();Check(State(m)==State(c),"candidate preserved");Check(c.CaptureSnapshot().Neurons.Single(n=>n.Id==3).Candidate!=null,"candidate exists");Trace("candidate",c);});
        Test("instruction-budget-no-commit-reset",()=> {var m=Single(Experiment008APrograms.Assemble("again: JMP again"),[]);Send(m,3,1);Check(m.GetStatistics().ExecutedInstructions==8192 && m.GetStatistics().Faults==1,"bounded activation");Trace("instruction-limit",m);});
        Test("saturated-stimulation-and-bounded-queue",()=> {var m=Single(Experiment008APrograms.Readout(),[]);for(int i=0;i<300;i++)Send(m,3,1);Check(m.ReadMemory(3)[1]==255,"counter saturates");for(int i=0;i<32;i++)Check(m.Environment.ScheduleV2(3,1,(ushort)(2000+i),2000+i,2003+i),"queue within budget");Check(!m.Environment.ScheduleV2(3,1,2033,2033,2036),"queue bounded");Trace("saturation",m);});
        Test("A-two-independent-homeostatic-owners",()=> {
            var m=Experiment008ANetwork.Bare();foreach(int id in new[]{3,4}){m.Core.InstallProgram(id,Experiment008APrograms.Homeostasis(),true);m.Core.ConfigureLocalPlasticity(new(){Owner=id,MutableBytes=[2],CodeEnabled=true});m.Core.Connect(id,5,1);}m.Core.InstallProgram(5,Experiment008APrograms.Readout(),true);m.Core.Freeze();
            for(int t=1;t<=64;t++){if(t%4!=0)Input(m,3,9,t);else{Input(m,3,0,t);Input(m,4,0,t);}m.RunUntil(t);}m.RunUntil(67);Check(m.ReadProgram(3)[2]==5&&m.ReadProgram(4)[2]==1,"two local excitability histories");Trace("A-two-owners",m);
        });
        Test("whole-exposure-budgets-survive-batches-and-restore",()=> {
            var m=Single(Experiment008APrograms.Assemble("HALT"),[]);for(int i=0;i<8192;i++)Send(m,3,0);m=m.CaptureCheckpoint().Restore();Throws(()=>Send(m,3,0));Check(m.GetStatistics().DeliveredSpikes==8192,"cumulative event cap");Trace("event-budget",m);
            var options=Experiment008ANetwork.Bare().Options with {AuditEnabled=false};var work=new NeuralMachine(options);work.Core.InstallProgram(3,Experiment008APrograms.Assemble("loop: JMP loop"),true);work.Core.Freeze();
            for(int i=0;i<245;i++)Send(work,3,0);work=work.CaptureCheckpoint().Restore();Throws(()=>Send(work,3,0));Check(work.GetStatistics().ExecutedInstructions==2_000_000,"cumulative instruction cap");Trace("total-instruction-budget",work);
        });
        Test("audit-cap-explicit-stop-and-no-silent-drop",()=> {
            var m=Single(Experiment008APrograms.Assemble("loop: JMP loop"),[]);bool stopped=false;for(int i=0;i<20;i++){try{Send(m,3,0);}catch(InvalidOperationException){stopped=true;break;}}
            Check(stopped&&m.ReadAudit().Count<=100000,"explicit audit stop");Trace("audit-limit",m);
        });
        Test("valid-shape-forbidden-candidate-and-denied-link-do-not-erase-RAM",()=> {
            var code=Experiment008APrograms.Assemble($"READ R0\nCONST R0 9\nSTR 7 R0\nBEGIN\nCONST R0 {(byte)OpCode.Recruit}\nPATCH 0 R0\nCOMMIT R7");var m=Single(code,[0]);Send(m,3,1);Check(m.ReadProgram(3).SequenceEqual(code)&&m.ReadMemory(3)[7]==9,"forbidden valid candidate rejected");Trace("forbidden-candidate",m);
        });
        Test("duplicate-and-expired-outcome-never-double-learn",()=> {
            var m=Experiment008ANetwork.Create();Input(m,0,3,1);m.RunUntil(3);Input(m,2,1,5);Input(m,2,1,5);m.RunUntil(8);Check(m.ReadMemory(3)[1]==1,"only one real outcome credit");
            var expired=Experiment008ANetwork.Create();Input(expired,0,3,1);expired.RunUntil(3);Check(expired.Environment.ScheduleV2(2,1,5,5,5),"expiry input valid");expired.RunUntil(8);Check(expired.ReadMemory(3)[1]==0,"expired observation cannot teach");Trace("duplicate-learning",m);Trace("expired-learning",expired);
        });
        Test("event-storm-stops-at-scheduler-boundary",()=> {
            var m=Experiment008ANetwork.Bare();foreach(var id in new[]{3,5})m.Core.InstallProgram(id,Experiment008APrograms.Relay(),true);m.Core.Connect(3,5,1);m.Core.Connect(5,3,1);m.Core.Freeze();
            // At-most-once v2 reception extinguishes even a long-deadline feedback cycle.
            Check(m.Environment.ScheduleV2(3,1,1,1,1000),"long valid deadline");m.RunUntil(1000);Check(m.GetStatistics().DeliveredSpikes==3 && m.GetStatistics().PendingSpikes==0,"bounded recurrent transport");Trace("storm",m);
        });
        Test("audit-reservation-prevents-partial-unaccounted-activation",()=> {
            var m=new NeuralMachine(Experiment008ANetwork.Bare().Options with {MaximumAuditRecords=12000});m.Core.InstallProgram(3,Experiment008APrograms.Assemble("loop: BEGIN\nJMP loop"),true);m.Core.Freeze();Input(m,3,0,1);Throws(()=>m.RunUntil(1));Check(m.GetStatistics().DeliveredSpikes==0 && m.GetStatistics().ExecutedInstructions==0 && m.GetStatistics().PendingSpikes==1,"stop before dequeue preserves budget boundary");Trace("audit-reservation",m);
        });
        writer.WriteEndArray();writer.Flush();
        using var result=new FileStream(Path.Combine(args[0],"results.json"),FileMode.CreateNew);JsonSerializer.Serialize(result,new{status=_failures==0?"IMPLEMENTED_TESTS_PASS":"FAILED",failures=_failures,tests=Results,fixtures=Summaries});
        Console.WriteLine($"008-A engineering assertions: {Results.Count-_failures}/{Results.Count} passed");return _failures==0?0:1;
    }
}

