using System.Security.Cryptography;
using System.Text.Json;
using Anam.Engine;
namespace Anam.Experiments;
/// <summary>Runs a single predeclared case. Scheduling and read-only analysis never supply learner updates.</summary>
public sealed class Experiment008BCase
{
    private readonly int _seed;
    private readonly string _mode,_condition;
    private readonly int[] _ids;
    private readonly NeuralMachine _live;
    private readonly Experiment008BStateMachine _reference;
    private readonly Experiment008BTrace _trace;
    private readonly Experiment008BWork _work=new();
    private readonly List<Experiment008BObservation> _observations=[];
    private readonly List<Experiment008BMilestone> _milestones=[];
    private readonly Dictionary<int,byte[]> _initialPrograms;
    private readonly SynapseStateSnapshot[] _initialSynapses;
    private readonly CancellationToken _cancellation;
    private long _referenceTransitions;
    private int _oracleChecks;
    /// <summary>Initializes one fresh eight-neuron machine and freezes Core before any experience.</summary>
    public Experiment008BCase(int seed,string mode,string condition,Experiment008BTrace trace,CancellationToken cancellation=default)
    {
        _seed=seed;_mode=mode;_condition=condition;_trace=trace;_cancellation=cancellation;
        _ids=condition=="SSC_RENAMED"?[7,6,5,4,3,2,1,0]:[0,1,2,3,4,5,6,7];
        _live=Experiment008ANetwork.Create(condition=="SSC_RENAMED"?"SSC":condition=="DATA"?"SS":condition,condition=="DATA",_ids);
        _reference=new(condition);_initialPrograms=new(){[_ids[3]]=_live.ReadProgram(_ids[3]),[_ids[4]]=_live.ReadProgram(_ids[4])};_initialSynapses=_live.CaptureSnapshot().Synapses;
        _work.Add(_live.GetStatistics(),_live.GetStatistics(),_live.ReadAudit().Count+1);
        _trace.Write(new{kind="case-start",seed,mode,condition,ids=_ids,snapshot=_live.CaptureProtocolSnapshot(),local=_live.ReadLocalPlasticityState(),audit=_live.ReadAudit()});
    }
    /// <summary>Executes acquisition, rest, reversal and read-only assessments within the cumulative case budget.</summary>
    public Experiment008BCaseResult Run()
    {
        Expose(0);Assess("acquisition",_seed&1,true,false);
        Advance(_live,_reference,_live.CurrentTick+32,[],"rest");Assess("post-rest",_seed&1,false,false);
        Expose(1);Assess("reversal",(_seed&1)^1,true,true);
        _work.Add(_live.GetStatistics(),_live.GetStatistics(),1);
        var audit=_live.ReadAudit();
        _trace.Write(new{kind="case-end",_seed,_mode,_condition,snapshot=_live.CaptureProtocolSnapshot(),local=_live.ReadLocalPlasticityState()});
        return new(_seed,_mode,_condition,_seed&1,_observations.ToArray(),_milestones.ToArray(),_work.Deliveries,_work.Instructions,_work.AuditRecords,
            _live.GetStatistics(),audit.Count(a=>a.Operation=="commit"&&a.Success&&a.Before!=a.After),audit.Count(a=>a.Origin=="Neuron"&&a.Operation.StartsWith("link-")),_referenceTransitions,_oracleChecks);
    }
    private void Expose(int block)
    {
        string stage=block==0?"acquisition":"reversal";int positive=(_seed&1)^block;
        foreach(var item in Experiment008BSchedule.Block(_seed,block,_mode)){
            long start=_live.CurrentTick;var inputs=new List<(long Tick,int Role,byte Payload)>();
            if(_mode!="rest")inputs.Add((start+item.CueOffset,item.Cue,3));
            if(item.OutcomeOffset is int offset)inputs.Add((start+offset,2,1));
            Advance(_live,_reference,start+40,inputs.ToArray(),stage+"-"+item.Index);
            var p=Probe(stage,"milestone",positive,1,7,positive);var n=Probe(stage,"milestone",1-positive,1,7,positive);
            _milestones.Add(new(stage,item.Index+1,p.Predicted,n.Predicted));
        }
    }
    private void Assess(string stage,int positive,bool causal,bool transfer)
    {
        string before=Fingerprint(_live);
        foreach(int phase in Enumerable.Range(0,4))foreach(int gap in new[]{3,7,11,15})foreach(int cue in new[]{0,1})_observations.Add(Probe(stage,"none",cue,phase,gap,positive));
        _observations.Add(Probe(stage,"silence",-1,1,15,positive));
        if(causal)foreach(string kind in new[]{"ram","program","synapse","both","cut","remove","data-config"})foreach(int cue in new[]{0,1})_observations.Add(Probe(stage,kind,cue,1,7,positive));
        if(transfer)foreach(int phase in Enumerable.Range(0,4))foreach(int gap in new[]{3,7,11,15})foreach(int cue in new[]{0,1})_observations.Add(Probe(stage,"cue-swap",cue,phase,gap,positive));
        if(before!=Fingerprint(_live))throw new InvalidOperationException("Read-only assessment changed the trained machine.");
    }
    private Experiment008BObservation Probe(string stage,string kind,int cue,int phase,int gap,int positive)
    {
        // Uniformly clear only obsolete communication/buffers at a quiescent boundary; retain every RAM byte.
        var clone=_live.CreateLocalIntervention(clearState:true,preservedMemoryAddresses:Enumerable.Range(0,256).ToArray());
        var model=_reference.Clone();model.Intervene(kind,positive);
        if(kind=="ram")clone=clone.CreateLocalIntervention(clearState:true,preservedMemoryAddresses:_condition=="DATA"?[4,5]:[]);
        if(kind is "program" or "both")clone=clone.CreateLocalIntervention(programs:_initialPrograms);
        if(kind is "synapse" or "both")clone=clone.CreateLocalIntervention(synapses:_initialSynapses);
        if(kind=="cut")clone=clone.CreateLocalIntervention(cutSource:_ids[3+positive]);
        if(kind=="remove")clone=clone.CreateLocalIntervention(removeNeuron:_ids[3+positive]);
        if(kind=="data-config" && _condition=="DATA")clone=clone.CreateLocalIntervention(clearState:true,preservedMemoryAddresses:Enumerable.Range(0,256).Except([4,5]).ToArray());
        long cueTick=clone.CurrentTick+4+phase;int physicalCue=kind=="cue-swap"?1-cue:cue;
        var before=clone.CaptureProtocolSnapshot();int auditStart=clone.ReadAudit().Count;
        var predicted=Advance(clone,model,cueTick+gap-1,cue<0?[]:[(cueTick,physicalCue,(byte)3)],"probe",write:false);
        var actual=clone.ReadAudit().Skip(auditStart).Where(a=>a.Operation=="activation"&&a.Actor==_ids[5]&&a.Success&&a.Tick<cueTick+gap).ToArray();
        var result=new Experiment008BObservation(stage,kind,cue,phase,gap,cue>=0&&cue==positive,actual.Length>0,actual.Length>0?checked((int)(actual.Min(a=>a.Tick)-cueTick)):null,predicted.Any(t=>t<cueTick+gap));
        _trace.Write(new{kind="probe",_seed,_mode,_condition,result,physicalCue,cueTick,potentialOutcomeTick=cueTick+gap,before,after=clone.CaptureProtocolSnapshot(),local=clone.ReadLocalPlasticityState(),audit=clone.ReadAudit().Skip(auditStart).ToArray()});
        return result;
    }
    private List<long> Advance(NeuralMachine m,Experiment008BStateMachine model,long end,(long Tick,int Role,byte Payload)[] inputs,string stage,bool write=true)
    {
        _cancellation.ThrowIfCancellationRequested();var before=m.GetStatistics();int auditStart=m.ReadAudit().Count;
        for(long tick=m.CurrentTick+1;tick<=end;tick++){
            _cancellation.ThrowIfCancellationRequested();
            foreach(var input in inputs.Where(e=>e.Tick==tick))Experiment008ANetwork.Input(m,_ids[input.Role],input.Payload,tick);
            if(tick%4==0)foreach(int owner in new[]{3,4})Experiment008ANetwork.Input(m,_ids[owner],0,tick);
            m.RunUntil(tick,_cancellation);
        }
        if(m.GetStatistics().PendingSpikes!=0)throw new InvalidOperationException("Diagnostic boundary not quiescent.");
        var delta=m.ReadAudit().Skip(auditStart).ToArray();_work.Add(before,m.GetStatistics(),delta.Length+1);
        var expected=new List<long>();long transitions=model.Transitions;
        foreach(var a in delta){
            int role=Array.IndexOf(_ids,a.Actor);
            if(role is not (3 or 4))continue;
            if(a.Operation=="local-before"){
                string sourceField=a.Detail.Split(';')[0].Split('=')[1];int source=int.Parse(sourceField);int localSource=source==255?255:Array.IndexOf(_ids,source);
                if(model.Apply(role-3,localSource))expected.Add(a.Tick+1);
            }
            if(a.Operation=="local-after"){
                if(!Convert.FromHexString(a.After).AsSpan(0,4).SequenceEqual(model.Ram(role-3)))throw new InvalidOperationException("Reference RAM transition mismatch.");_oracleChecks++;
            }
        }
        foreach(int owner in new[]{0,1}){
            var program=m.ReadProgram(_ids[3+owner]);if(program.Length<3)continue;
            int actual=_condition=="DATA"?m.ReadMemory(_ids[3+owner])[4]:program[2];if(actual!=model.Threshold(owner))throw new InvalidOperationException("Reference configuration mismatch.");
        }
        _referenceTransitions+=model.Transitions-transitions;
        var observed=delta.Where(a=>a.Operation=="activation"&&a.Actor==_ids[5]&&a.Success).Select(a=>a.Tick).Order().ToArray();
        if(!expected.Order().SequenceEqual(observed))throw new InvalidOperationException("Standalone state-machine/readout mismatch.");
        if(m.GetStatistics().Faults!=0)throw new InvalidOperationException("VM fault in scientific case.");
        if(write)_trace.Write(new{kind="training",_seed,_mode,_condition,stage,inputs=inputs.Select(i=>new{i.Tick,i.Role,i.Payload}).ToArray(),snapshot=m.CaptureProtocolSnapshot(),local=m.ReadLocalPlasticityState(),audit=delta});
        return expected;
    }
    private static string Fingerprint(NeuralMachine m)=>Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new{state=m.CaptureProtocolSnapshot(),local=m.ReadLocalPlasticityState(),audit=m.ReadAudit().Count})));
}
