using System.IO.Compression;
using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;

namespace Anam.Evidence.Tests;

/// <summary>Nonconfirmatory mechanism fixtures and prospective workload feasibility gate.</summary>
public static class EvidenceValidation
{
    private static StreamWriter _trace = null!;
    private static readonly List<object> Results = [];
    private static void Check(bool pass, string detail) { if (!pass) throw new InvalidOperationException(detail); }
    private static void Record(object item) => _trace.WriteLine(JsonSerializer.Serialize(item));
    private static void Fixture(string name, Action action)
    {
        try { action(); Results.Add(new { name, status = "PASS" }); }
        catch (Exception e) { Results.Add(new { name, status = "FAIL", error = e.ToString() }); }
    }
    private static void Episode(NeuralMachine m, string condition, int context, int cue, bool outcome, int phase=0, int gap=3, int reveal=4)
    {
        int offset=m.ReadAudit().Count;
        try { Experiment008DNetwork.Episode(m,context,cue,outcome,phase,gap,reveal); }
        finally { Record(new {condition,context,cue,outcome,phase,gap,reveal,tick=m.CurrentTick,evidence=Cells(m,condition),audit=m.ReadAudit().Skip(offset)}); }
        Check(m.GetStatistics().Faults==0,"VM fault");
    }
    private static int[] Cells(NeuralMachine m,string condition) => new[]{1,2}.SelectMany(c=>new[]{0,1}.Select(q=>Experiment008DNetwork.Evidence(m,condition,c,q))).ToArray();
    private static long[] Outputs(NeuralMachine m,int offset=0)=>m.ReadAudit().Skip(offset).Where(a=>a.Operation=="activation"&&a.Actor==5&&a.Success).Select(a=>a.Tick).ToArray();

    /// <summary>Runs only development fixtures, writing new files and never drawing confirmatory seeds.</summary>
    public static int Run(string[] args)
    {
        if(args.Length!=2||Directory.Exists(args[1]))throw new ArgumentException("mechanics|preflight NEW_DIRECTORY");
        Directory.CreateDirectory(args[1]);
        using var gzip=new GZipStream(File.Open(Path.Combine(args[1],"traces.jsonl.gz"),FileMode.CreateNew),CompressionLevel.Fastest);
        using var writer=new StreamWriter(gzip); _trace=writer;
        if(args[0]=="mechanics")Mechanics();else if(args[0]=="preflight")Preflight();else throw new ArgumentException("Unknown mode");
        bool pass=Results.All(r=>JsonSerializer.SerializeToElement(r).GetProperty("status").GetString()=="PASS");
        File.WriteAllText(Path.Combine(args[1],"results.json"),JsonSerializer.Serialize(new{version="008D-v1",mode=args[0],confirmatory=false,status=pass?"PASS":"BLOCKED",results=Results},new JsonSerializerOptions{WriteIndented=true}));
        return pass?0:1;
    }

    private static void Mechanics()
    {
        Fixture("exhaustive-bounded-transitions-and-C-D-equivalence",()=>{
            foreach(int value in Enumerable.Range(-3,7))foreach(bool outcome in new[]{false,true}){
                var c=Experiment008DNetwork.Create();var d=Experiment008DNetwork.Create("D");
                for(int i=0;i<Math.Abs(value);i++){Episode(c,"C",1,0,value>0);Episode(d,"D",1,0,value>0);}
                Episode(c,"C",1,0,outcome);Episode(d,"D",1,0,outcome);
                int expected=Math.Clamp(value+(outcome?1:-1),-3,3);
                Check(Cells(c,"C").SequenceEqual(new[]{expected,0,0,0}),"Incorrect signed transition");
                Check(Cells(c,"C").SequenceEqual(Cells(d,"D")),"Representation mismatch");
                Check(Outputs(c).SequenceEqual(Outputs(d)),"Prediction mismatch");
            }
        });
        Fixture("independent-context-cue-state-single-exception-and-sustained-change",()=>{
            foreach(string condition in new[]{"C","D","L","N","S"}){
                var m=Experiment008DNetwork.Create(condition);
                for(int i=0;i<4;i++)foreach(int context in new[]{1,2})foreach(int cue in new[]{0,1})Episode(m,condition,context,cue,context==1?cue==0:cue==1);
                int[] initial=Cells(m,condition);
                var clone=Experiment008DNetwork.Clone(m,condition); Episode(clone,condition,1,0,false);
                Check(Cells(m,condition).SequenceEqual(initial),"Diagnostic leaked into main");
                Check(Cells(clone,condition)[0]==(condition=="N"?0:condition=="L"?-1:2),"Single exception transition");
                for(int i=0;i<6;i++)Episode(m,condition,2,1,false);
                Check(Cells(m,condition).Take(3).SequenceEqual(initial.Take(3)),"Cross-association overwrite");
                Check(Cells(m,condition)[3]==(condition=="N"?0:condition=="L"?-1:-3),"Sustained change transition");
            }
        });
        Fixture("timing-grid-no-early-negative-and-no-late-legal-outcome-loss",()=>{
            foreach(string condition in new[]{"C","D"})foreach(int phase in Enumerable.Range(0,4))foreach(int gap in new[]{3,7})foreach(int reveal in new[]{4,7}){
                var m=Experiment008DNetwork.Create(condition);Episode(m,condition,1,0,true,phase,gap,reveal);
                Check(Cells(m,condition)[0]==1,"Legal late outcome classified absent");
                long physical=1+phase+gap+reveal;
                Check(!m.ReadAudit().Any(a=>a.Operation=="commit"&&a.Tick<=physical),"Updated before outcome arrived");
                Check(m.ReadMemory(3)[7]==1,"Double or missing update");
                var absence=Experiment008DNetwork.Create(condition);Episode(absence,condition,1,0,false,phase,gap,reveal);
                Check(Cells(absence,condition)[0]==-1,"Missing negative update");
                Check(!absence.ReadAudit().Any(a=>a.Operation=="commit"&&a.Tick<=1+phase+gap+7),"Negative evidence before latest permitted outcome");
            }
        });
        Fixture("no-self-generated-outcome-rest-reset-snapshot-and-program-causality",()=>{
            foreach(string condition in new[]{"C","D"}){
                var m=Experiment008DNetwork.Create(condition);for(int i=0;i<3;i++)Episode(m,condition,1,0,true);
                var reset=Experiment008DNetwork.Clone(m,condition);var snapshot=m.CaptureCheckpoint().Restore();
                Check(Cells(reset,condition).SequenceEqual(Cells(m,condition)),"Fast reset erased evidence");
                int offset=m.ReadAudit().Count;Episode(m,condition,1,0,false);Episode(snapshot,condition,1,0,false);Episode(reset,condition,1,0,false);
                Check(Outputs(m,offset).Length==1&&Cells(m,condition)[0]==2,"Own prediction was interpreted as outcome");
                Check(Experiment008C1BDiagnostics.Fingerprint(m)==Experiment008C1BDiagnostics.Fingerprint(snapshot),"Checkpoint mismatch");
                Check(Cells(reset,condition).SequenceEqual(Cells(m,condition)),"Reset changed transition");
                var fresh=Experiment008DNetwork.Create(condition);for(int i=0;i<3;i++)Episode(fresh,condition,1,0,true);Episode(fresh,condition,1,0,false);
                Check(Experiment008C1BDiagnostics.Fingerprint(m)==Experiment008C1BDiagnostics.Fingerprint(fresh),"Fresh instance replay mismatch");
                var before=Cells(m,condition);Experiment008CNetwork.Advance(m,m.CurrentTick+256);
                Check(Cells(m,condition).SequenceEqual(before),"Rest decay");
                var lesion=m.CreateLocalIntervention(programs:new Dictionary<int,byte[]>{{3,Experiment008DPrograms.Owner(condition)}});
                Check(Cells(lesion,condition)[0]==(condition=="C"?0:2),"Code lesion lacks expected effect");
                Record(new{condition,restState=m.CaptureProtocolSnapshot(),local=m.ReadLocalPlasticityState()});
            }
        });
        Fixture("exact-VM-origin-byte-provenance-and-next-activation-execution",()=>{
            var m=Experiment008DNetwork.Create();Episode(m,"C",1,0,true);
            var audit=m.ReadAudit();var commit=audit.Single(a=>a.Operation=="commit");
            Check(commit.Origin=="Neuron"&&commit.Actor==3&&commit.InstructionOffset>=0&&commit.Success,"Commit provenance");
            var before=Convert.FromHexString(commit.Before);var after=Convert.FromHexString(commit.After);
            Check(before.Length==after.Length&&Enumerable.Range(0,before.Length).Where(i=>before[i]!=after[i]).SequenceEqual(new[]{2})&&after[2]==4,"Invalid byte replacement");
            var executed=audit.First(a=>a.Operation=="instruction"&&a.Actor==3&&a.Tick>commit.Tick&&a.InstructionOffset==3);
            Check(Convert.FromHexString(executed.Detail)[5]==4,"Modified operand not executed");
            Check(audit.Any(a=>a.Operation=="patch"&&a.Actor==3&&a.InstructionOffset>=0&&a.After=="4"),"No exact PATCH");
        });
        Fixture("independent-FSM-event-transport-and-predictions",()=>{
            var m=Experiment008DNetwork.Create();var f=new Experiment008DFsm();
            for(int i=0;i<32;i++){
                int context=1+i%2,cue=(i/2)%2,phase=i%4,gap=i%2==0?3:7,reveal=i%3==0?7:4;bool outcome=i%5<3;
                long start=m.CurrentTick;int offset=m.ReadAudit().Count;
                var input=new List<Experiment008C2Event>{new(start+1+phase,6,(byte)context),new(start+1+phase+gap,cue,3)};
                if(outcome)input.Add(new(start+1+phase+gap+reveal,2,1));
                Episode(m,"C",context,cue,outcome,phase,gap,reveal);var step=f.Advance(start+40,input.ToArray());
                Check(Outputs(m,offset).SequenceEqual(step.Outputs),"Independent FSM prediction mismatch");
                var states=JsonSerializer.SerializeToElement(f.Snapshot()).GetProperty("state").EnumerateArray().Select(a=>a.GetBytesFromBase64()).ToArray();
                foreach(int c in new[]{1,2})foreach(int q in new[]{0,1})Check(states[q][3+c]-3==Experiment008DNetwork.Evidence(m,"C",c,q),"FSM evidence mismatch");
                Record(new{fsm=f.Snapshot(),step.Audit,step.Outputs});
            }
            Check(JsonSerializer.Serialize(f.Snapshot())==JsonSerializer.Serialize(f.Clone().Snapshot()),"FSM snapshot mismatch");
        });
    }

    private static void Preflight()
    {
        // Target-independent candidate: 12 acquisition + 12 stationary + 16 reversal opportunities per cell.
        // Four cells remain balanced throughout; maximal prediction/output traffic is a resource stressor only.
        Fixture("continuous-live-candidate-workload-160-opportunities",()=>{
            var m=Experiment008DNetwork.Create();var ledger=new Experiment008C1BWork(200000);
            Record(new{candidate=new{acquisitionPerCell=12,stationaryPerCell=12,reversalPerCell=16},initial=m.CaptureProtocolSnapshot(),audit=m.ReadAudit()});
            var initial=m.GetStatistics();ledger.Add("initial",initial,initial,m.ReadAudit().Count);
            int completed=0;
            try {
                for(int round=0;round<40;round++)foreach(int context in new[]{1,2})foreach(int cue in new[]{0,1}){
                    var before=m.GetStatistics();int offset=m.ReadAudit().Count;
                    try{Episode(m,"C",context,cue,true,round%4,round%2==0?3:7,round%2==0?4:7);completed++;}
                    finally{ledger.Add("live",before,m.GetStatistics(),m.ReadAudit().Count-offset);}
                }
            }
            finally{Record(new{completed,requested=160,statistics=m.GetStatistics(),ledger.Total,ledger.Categories,local=m.ReadLocalPlasticityState()});}
        });
    }
}

