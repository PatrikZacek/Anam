using System.Security.Cryptography;
using System.Text.Json;
using Anam.Engine;

namespace Anam.Experiments;
/// <summary>Uniform experiment I/O over the unchanged VM or the independent FSM.</summary>
public sealed class Experiment008C2Subject
{
    private NeuralMachine? _vm;
    private Experiment008C2Fsm? _fsm;
    private readonly string _condition;
    private SynapseStateSnapshot[]? _initialSynapses;
    private Experiment008C2Subject(string condition,bool blank) { _condition=condition; }
    /// <summary>Creates a target-independent initial learner.</summary>
    public Experiment008C2Subject(string condition):this(condition,true)
    {
        _condition=condition;
        if(condition=="FSM")_fsm=new();else _vm=Experiment008CNetwork.Create(condition=="SHUFFLED"?"SC":condition);
        _initialSynapses=_vm?.CaptureSnapshot().Synapses;
    }
    /// <summary>Logical time, not a target hint.</summary>
    public long Tick=>_vm?.CurrentTick??_fsm!.Tick;
    /// <summary>Complete visible VM/FSM state and local permissions.</summary>
    public object Snapshot()=>_vm!=null?new{protocol=_vm.CaptureProtocolSnapshot(),local=_vm.ReadLocalPlasticityState()}:_fsm!.Snapshot();
    /// <summary>Initial audit records, charged once for each genuinely fresh instance.</summary>
    public object[] InitialAudit()=>_vm?.ReadAudit().Cast<object>().ToArray()??[];
    /// <summary>Noninterference fingerprint over state, permissions and append-only audit identity.</summary>
    public string Fingerprint()=>Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new{state=Snapshot(),auditCount=_vm?.ReadAudit().Count??0,lastAudit=_vm?.ReadAudit().LastOrDefault()})));
    /// <summary>Detached snapshot restore and optional intervention, never a live Core operation.</summary>
    public Experiment008C2Subject Clone(string intervention="none",int cue=0,bool fastReset=true)
    {
        var c=new Experiment008C2Subject(_condition,true){_initialSynapses=_initialSynapses};
        if(_fsm!=null){c._fsm=_fsm.Clone(fastReset);c._fsm.Intervene(intervention,cue);return c;}
        c._vm=fastReset?Experiment008CNetwork.ProbeClone(_vm!,_condition):_vm!.CaptureCheckpoint().Restore();
        if(intervention=="program")c._vm=c._vm.CreateLocalIntervention(programs:new[]{3,4}.ToDictionary(id=>id,id=>Experiment008CPrograms.Owner(_condition=="DATA")));
        if(intervention=="config"&&_condition=="DATA")c._vm=c._vm.CreateLocalIntervention(clearState:true);
        if(intervention=="synapse")c._vm=c._vm.CreateLocalIntervention(synapses:_initialSynapses);
        if(intervention=="cut-output")c._vm=c._vm.CreateLocalIntervention(cutSource:3+cue);
        if(intervention=="cut-context")c._vm=c._vm.CreateLocalIntervention(cutSource:6);
        if(intervention=="cut-cue")c._vm=c._vm.CreateLocalIntervention(cutSource:cue);
        if(intervention=="remove-owner")c._vm=c._vm.CreateLocalIntervention(removeNeuron:3+cue);
        if(intervention=="snapshot")c._vm=c._vm.CaptureCheckpoint().Restore();
        return c;
    }
    /// <summary>Schedules only observed events; returns actual outputs and incremental evidence.</summary>
    public Experiment008C2Step Advance(long end,Experiment008C2Event[] inputs)
    {
        if(_fsm!=null){long events=_fsm.Deliveries,work=_fsm.Transitions;var result=_fsm.Advance(end,inputs);return new(_fsm.Deliveries-events,_fsm.Transitions-work,result.Audit,result.Outputs);}
        var before=_vm!.GetStatistics();int offset=_vm.ReadAudit().Count;
        Experiment008CNetwork.Advance(_vm,end,inputs.Select(e=>(e.Tick,e.Port,e.Value)).ToArray());
        var after=_vm.GetStatistics();var audit=_vm.ReadAudit().Skip(offset).ToArray();
        if(after.Faults!=before.Faults)throw new InvalidOperationException("VM fault");
        return new(after.DeliveredSpikes-before.DeliveredSpikes,after.ExecutedInstructions-before.ExecutedInstructions,audit.Cast<object>().ToArray(),audit.Where(a=>a.Operation=="activation"&&a.Actor==5&&a.Success).Select(a=>a.Tick).ToArray());
    }
}
