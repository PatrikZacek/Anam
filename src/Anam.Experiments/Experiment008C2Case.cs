using System.Text.Json;

namespace Anam.Experiments;
/// <summary>Frozen-shape complete scientific case; environmental schedules and read-only assessment are isolated from the learners.</summary>
public sealed class Experiment008C2Case(int index,string condition,bool development,Experiment008C1BTrace trace)
{
    private readonly Experiment008C2Schedule _schedule=new(index,development);
    private readonly Experiment008C2Cost _cost=new(condition=="FSM");
    private readonly List<object> _observations=[];
    private readonly Experiment008C2Subject _live=new(condition);
    private Experiment008C2Subject? _recoveryStart;
    private string _stage="initial",_operation="initial";
    private int _point,_opportunities,_probes,_diagnosticOpportunities;
    private void Root(Experiment008C2Subject s,string category)
    {
        var audit=s.InitialAudit();
        trace.Write(new{kind="initial",index,condition,development,category,state=s.Snapshot(),audit});
        _cost.Add(category,0,0,audit.Length);
    }
    private void Advance(Experiment008C2Subject s,long end,Experiment008C2Event[] inputs,string category,string label)
    {
        _operation=category+"/"+label;var before=s.Snapshot();var step=s.Advance(end,inputs);
        trace.Write(new{kind="advance",index,condition,stage=_stage,point=_point,category,label,inputs,before,after=s.Snapshot(),step.Deliveries,step.Work,audit=step.Audit,step.Outputs});
        _cost.Add(category,step.Deliveries,step.Work,step.Audit.Length);
    }
    private void Train(Experiment008C2Subject s,string stage,int i,string category,bool swap=false,bool removed=false)
    {
        var events=_schedule.Events(s.Tick,stage,i,condition=="SHUFFLED",swap,removed);
        Advance(s,s.Tick+40,events,category,"training");if(category=="live")_opportunities++;else _diagnosticOpportunities++;
    }
    private void Probe(Experiment008C2Subject source,string category,string intervention,int context,int cue,int phase=0,int gap=3)
    {
        _operation=category+"/"+intervention;string fingerprint=source.Fingerprint();
        var clone=source.Clone(intervention,cue);long start=clone.Tick,ct=start+1+phase,qt=ct+gap;
        if(intervention=="reordered")(ct,qt)=(qt,ct);
        int port=intervention=="physical-swap"?1-cue:cue;
        var events=new List<Experiment008C2Event>();
        if(intervention!="missing-context")events.Add(new(ct,6,(byte)context));
        if(intervention!="missing-cue")events.Add(new(qt,port,3));
        if(intervention=="distractor")events.Add(new(start+2,7,9));
        long end=Experiment008C1BDiagnostics.End(ct,qt);var before=clone.Snapshot();
        var step=clone.Advance(end,events.OrderBy(e=>e.Tick).ToArray());
        string response=Experiment008C1BDiagnostics.Classify(step.Outputs,qt,qt+4,intervention!="missing-cue");
        var result=new{stage=_stage,point=_point,category,intervention,context,cue,phase,gap,expected=development?(bool?)null:_schedule.Expected(_stage=="E"?"E":"F",context,cue),response,latency=step.Outputs.Length==1?(long?)(step.Outputs[0]-qt):null};
        trace.Write(new{kind="probe",index,condition,result,inputs=events,before,after=clone.Snapshot(),end,qt,reveal=qt+4,step.Deliveries,step.Work,audit=step.Audit,step.Outputs});
        _cost.Add(category,step.Deliveries,step.Work,step.Audit.Length);
        _observations.Add(result);_probes++;
        if(source.Fingerprint()!=fingerprint)throw new InvalidOperationException("Clone leakage");
    }
    private void Grid(Experiment008C2Subject s,string category,string intervention)
    {foreach(int context in new[]{1,2})foreach(int cue in new[]{0,1})Probe(s,category,intervention,context,cue);}
    private void Robustness()
    {foreach(int phase in Enumerable.Range(0,4))foreach(int gap in new[]{3,7,11})foreach(int context in new[]{1,2})foreach(int cue in new[]{0,1})Probe(_live,"robustness","distractor",context,cue,phase,gap);}
    /// <summary>Runs fixed exposure and all diagnostics; any technical interruption is durable and blocks further study batches.</summary>
    public object Run()
    {
        string status="COMPLETE";string? error=null;
        try
        {
            _schedule.Validate();Root(_live,"live");
            foreach(string stage in new[]{"A","B","C","E","F"})
            {
                _stage=stage;
                for(int i=0;i<8;i++){_point=i+1;Train(_live,stage,i,"live");if(i is 1 or 3 or 5)Grid(_live,"trajectory","none");}
                Grid(_live,"endpoint","none");
                if(stage is "B" or "E")foreach(string intervention in new[]{"program","config","synapse","cut-output","cut-context","cut-cue","remove-owner","snapshot","missing-context","missing-cue"})Grid(_live,"causal",intervention);
                if(stage=="C")
                {
                    _stage="D";_point=0;Advance(_live,_live.Tick+32,[],"live","retention");Grid(_live,"endpoint","none");Robustness();
                }
                if(stage=="E"){Robustness();_recoveryStart=_live.Clone(fastReset:false);}
            }
            _stage="F-diagnostics";_point=8;
            Grid(_live,"robustness","physical-swap");Grid(_live,"robustness","reordered");Grid(_live,"robustness","identifier-rename");
            string unchanged=_live.Fingerprint();
            var retained=_recoveryStart!.Clone();var fresh=new Experiment008C2Subject(condition);Root(fresh,"causal");
            for(int i=0;i<8;i++){Train(retained,"F",i,"causal");Train(fresh,"F",i,"causal");}
            Grid(retained,"causal","recovery-retained");Grid(fresh,"causal","recovery-fresh");
            var swapped=_live.Clone();for(int i=0;i<8;i++)Train(swapped,"F",i,"robustness",swap:true);Grid(swapped,"robustness","physical-swap");
            var removed=new Experiment008C2Subject(condition);Root(removed,"causal");for(int i=0;i<8;i++)Train(removed,"F",i,"causal",removed:true);Grid(removed,"causal","removed-outcome");
            if(_live.Fingerprint()!=unchanged)throw new InvalidOperationException("Detached training leakage");
            if(_opportunities!=40||_diagnosticOpportunities!=32||_probes!=288)throw new InvalidOperationException("Incomplete protocol");
        }
        catch(Exception e){status="TECHNICAL_FAILURE";error=e.ToString();}
        try{_cost.Add("endpoint",0,0,0);}catch(Exception e){status="TECHNICAL_FAILURE";error=e.Message;}
        trace.Write(new{kind="case-end",index,condition,status,stage=_stage,operation=_operation,total=_cost.Total,categories=_cost.Categories,error});
        return new{version="008C2-v1",index,seed=_schedule.Seed,family=_schedule.Family,condition,development,status,error,
            opportunities=_opportunities,diagnosticOpportunities=_diagnosticOpportunities,probes=_probes,total=_cost.Total,categories=_cost.Categories,
            workUnit=condition=="FSM"?"accepted FSM transitions":"VM instructions",fsmLogicalCapacity=condition=="FSM"?(int?)Experiment008C2Fsm.LogicalCapacityBytes:null,observations=_observations};
    }
}
