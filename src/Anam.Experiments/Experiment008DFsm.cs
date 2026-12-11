namespace Anam.Experiments;

/// <summary>Independent bounded state machine with generic delayed transport; never invokes neural bytecode.</summary>
public sealed class Experiment008DFsm
{
    private readonly byte[][] _state = [new byte[8], new byte[8]];
    private readonly bool[,] _links = new bool[8,8];
    private readonly bool[] _removed = new bool[2];
    private readonly ushort[] _epochs = new ushort[8], _seen = new ushort[8];
    private readonly long[] _deadlines = new long[8];
    private readonly PriorityQueue<(int Source,int Target,byte Value,ushort Epoch,long Deadline), (long Tick,long Sequence)> _queue = new();
    private long _sequence;
    /// <summary>Current logical time.</summary>
    public long Tick { get; private set; }
    /// <summary>Accepted event transitions, not VM instructions.</summary>
    public long Transitions { get; private set; }
    /// <summary>Attempted event deliveries, including rejected transport envelopes.</summary>
    public long Deliveries { get; private set; }
    /// <summary>Explicit bounded logical storage, excluding CLR allocator overhead measured by the watchdog.</summary>
    public const int LogicalCapacityBytes = 16 + 64 + 2 + 96 + 32 * 29 + 32;
    /// <summary>Creates four neutral associations and target-independent physical interfaces.</summary>
    public Experiment008DFsm()
    {
        foreach(var state in _state){state[4]=3;state[5]=3;}
        foreach (var (s,t) in new[] { (0,3),(1,4),(2,3),(2,4),(6,3),(6,4),(3,5),(4,5) }) _links[s,t] = true;
    }
    /// <summary>Detached fixed-capacity state for audit and replay.</summary>
    public object Snapshot() => new { Tick, Transitions, Deliveries, sequence=_sequence, state=_state.Select(s=>s.ToArray()).ToArray(),
        links=Enumerable.Range(0,8).Select(s=>Enumerable.Range(0,8).Where(t=>_links[s,t]).ToArray()).ToArray(), removed=_removed.ToArray(), epochs=_epochs.ToArray(),seen=_seen.ToArray(), deadlines=_deadlines.ToArray(), pending=_queue.Count };
    /// <summary>Independent quiescent snapshot restore; fast reset preserves only four association evidence bytes.</summary>
    public Experiment008DFsm Clone(bool fastReset=false)
    {
        if (_queue.Count!=0) throw new InvalidOperationException("FSM checkpoint must be quiescent.");
        var c=new Experiment008DFsm { Tick=Tick, Transitions=Transitions, Deliveries=Deliveries, _sequence=_sequence };
        for(int i=0;i<2;i++){_state[i].CopyTo(c._state[i],0);if(fastReset)Array.Clear(c._state[i],0,4);}
        Array.Copy(_links,c._links,_links.Length);_removed.CopyTo(c._removed,0);
        if(!fastReset){_epochs.CopyTo(c._epochs,0);_seen.CopyTo(c._seen,0);_deadlines.CopyTo(c._deadlines,0);}return c;
    }
    /// <summary>Detached diagnostic lesion/reset; not an observed learner input.</summary>
    public void Intervene(string kind,int cue)
    {
        if(kind=="config")foreach(var s in _state){s[4]=3;s[5]=3;}
        if(kind=="remove-owner")_removed[cue]=true;
        int source=kind switch {"cut-output"=>3+cue,"cut-context"=>6,"cut-cue"=>cue,_=>-1};
        if(source>=0)for(int t=0;t<8;t++)_links[source,t]=false;
        if(kind=="synapse"){var initial=new Experiment008DFsm();Array.Copy(initial._links,_links,_links.Length);}
        // Fixed-code FSM has no mutable program; program reset is explicitly null, as in DATA.
    }
    private static void Update(byte[] s, bool outcome) { int address=3+s[3]; s[address]=(byte)Math.Clamp(s[address]+(outcome?1:-1),0,6); if(s[7]<255)s[7]++; }
    private void Enqueue(long tick,int source,int target,byte value,ushort epoch,long deadline)
    {
        if(_queue.Count>=32)throw new InvalidOperationException("FSM queue capacity");
        _queue.Enqueue((source,target,value,epoch,deadline),(tick,_sequence++));
    }
    /// <summary>Consumes only sensory events and generic clock ticks; emits complete transition evidence.</summary>
    public (object[] Audit,long[] Outputs) Advance(long end,Experiment008C2Event[] inputs)
    {
        if(end<Tick)throw new ArgumentOutOfRangeException(nameof(end));
        var audit=new List<object>();var outputs=new List<long>();
        for(long tick=Tick+1;tick<=end;tick++)
        {
            foreach(var e in inputs.Where(e=>e.Tick==tick))Enqueue(tick,255,e.Port,e.Value,checked((ushort)tick),tick+3);
            if(tick%4==0)foreach(int owner in new[]{3,4})Enqueue(tick,255,owner,0,checked((ushort)tick),tick+3);
            int perTick=0;
            while(_queue.TryPeek(out _,out var priority)&&priority.Tick<=tick)
            {
                if(++perTick>128||Deliveries>=8192)throw new InvalidOperationException("FSM delivery limit");
                var e=_queue.Dequeue();Deliveries++;Tick=tick;
                bool accepted=e.Epoch>=_epochs[e.Target]&&tick<=e.Deadline;
                if(accepted&&e.Epoch>_epochs[e.Target]){_epochs[e.Target]=e.Epoch;_deadlines[e.Target]=e.Deadline;_seen[e.Target]=0;}
                ushort bit=(ushort)(1<<(e.Source==255?8:e.Source));
                accepted=accepted&&e.Deadline==_deadlines[e.Target]&&(_seen[e.Target]&bit)==0;
                byte[]? before=e.Target is 3 or 4 ? _state[e.Target-3].ToArray():null;
                bool emit=false;
                if(accepted)
                {
                    _seen[e.Target]|=bit;Transitions++;
                    if(e.Target is 0 or 1 or 2 or 6)emit=true;
                    else if(e.Target==5)outputs.Add(tick);
                    else if(e.Target is 3 or 4 && !_removed[e.Target-3])
                    {
                        var s=_state[e.Target-3];
                        if(e.Source==255){if(s[1]>0)s[1]--;if(s[2]>0&&--s[2]==0){if(s[3] is not (1 or 2))throw new InvalidOperationException("FSM invalid eligibility");Update(s, false);}}
                        else if(e.Source==6){if(e.Value is 1 or 2){s[0]=e.Value;s[1]=4;}else s[1]=0;}
                        else if(e.Source==2){if(s[2]>0){s[2]=0;Update(s, true);}}
                        else if(s[1]>0){s[3]=s[0];s[2]=4;emit=s[3+s[0]]>3;}
                    }
                    if(emit)for(int target=0;target<8;target++)if(_links[e.Target,target])Enqueue(tick+1,e.Target,target,e.Target is 3 or 4?(byte)1:e.Value,e.Epoch,e.Deadline);
                }
                audit.Add(new {tick,source=e.Source,target=e.Target,value=e.Value,epoch=e.Epoch,deadline=e.Deadline,accepted,before,after=e.Target is 3 or 4?_state[e.Target-3].ToArray():null,emit});
            }
            Tick=tick;
        }
        if(_queue.Count!=0)throw new InvalidOperationException("FSM nonquiescent boundary");
        return(audit.ToArray(),outputs.ToArray());
    }
}

