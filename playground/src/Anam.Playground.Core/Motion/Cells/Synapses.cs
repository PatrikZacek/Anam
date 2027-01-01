namespace Anam.Cells;

public readonly record struct SynapseState(int Source, int Target, byte Strength);
public readonly record struct MotorDriver(int Motor, int Cell, byte Signal);
internal readonly record struct LinkRequest(int Target, byte Amount, bool Motor);
public sealed record MediumImage(bool FixedWiring, bool Opened, bool Ambient, int MotorCount,
    SynapseState[] Edges, int[] PreviousSpikes, MotorDriver[] Drivers, Direction[] Blocked, Flight[] Pending);
public sealed partial record NetworkState
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public MediumImage? Synaptic { get; init; }
}

/// <summary>One synchronous propagation barrier. Fixed hardware wires and
/// learned directed edges have independent namespaces. No task or reward inputs.</summary>
internal sealed partial class SynapticMedium
{
    internal const int Radius=8, Seed=128, Limit=255;
    internal bool FixedWiring;
    internal bool Ambient { get; private set; }
    bool opened;
    internal int MotorCount=>drivers.Length;
    MotorDriver?[] drivers=[];
    readonly SortedDictionary<(int From,int To),byte> edges=new();
    readonly Dictionary<int,int> fanOut=[];
    HashSet<int> recent=[];
    public void Open(int count,bool ambient)
    {
        if(count is <0 or >256)throw new ArgumentOutOfRangeException(nameof(count));
        if(opened)throw new InvalidOperationException("Motor endpoint layout already sealed");
        opened=true;
        drivers=new MotorDriver?[count];
        Ambient=ambient;
        FixedWiring=false;
    }
    public int? Driver(int index)=>drivers[index]?.Cell;
    public byte Signal(int index)=>drivers[index]?.Signal??0;
    public SynapseState[] Edges()=>edges.Select(x=>new SynapseState(x.Key.From,x.Key.To,x.Value)).ToArray();
    public MediumImage? Capture()
    {
        if(!FixedWiring&&!opened&&edges.Count==0&&recent.Count==0&&refused.Count==0&&occupied.Count==0)return null;
        return new(FixedWiring,opened,Ambient,MotorCount,Edges(),recent.Order().ToArray(),
            drivers.OfType<MotorDriver>().ToArray(),refused.OrderBy(d=>d.Source).ThenBy(d=>d.Target).ToArray(),
            active.SelectMany(i=>waiting[i]).ToArray());
    }
    public void Restore(NetworkState state,List<McuCell> cells,HashSet<int> reserved)
    {
        bool Valid(int k)=>(uint)k<cells.Count&&!cells[k].Retired&&cells[k].Kind==CellKind.Neuron;
        if(state.Synaptic is {} s){
            if(s.MotorCount is <0 or >256||s.Edges==null||s.PreviousSpikes==null||s.Drivers==null||
               (!s.Opened&&(s.Ambient||s.MotorCount!=0))||s.FixedWiring&&s.Opened||
               reserved.Any(m=>m<s.MotorCount)||
               (s.FixedWiring||state.Tick==0)&&(s.Edges.Length!=0||s.PreviousSpikes.Length!=0||s.Drivers.Length!=0))
                throw new InvalidDataException("Invalid synaptic configuration");
            if(s.Opened)Open(s.MotorCount,s.Ambient);
            FixedWiring=s.FixedWiring;
            foreach(var e in s.Edges){
                if(!Valid(e.Source)||!Valid(e.Target)||e.Source==e.Target||e.Strength==0||
                   fanOut.GetValueOrDefault(e.Source)>=Limit||!edges.TryAdd((e.Source,e.Target),e.Strength))
                    throw new InvalidDataException("Invalid, excessive or duplicate synapse");
                fanOut[e.Source]=fanOut.GetValueOrDefault(e.Source)+1;
            }
            RestoreTransport(s,cells,state.Tick);
            foreach(int k in s.PreviousSpikes)
                if(!Valid(k)||!recent.Add(k))throw new InvalidDataException("Invalid contact trace");
            foreach(var d in s.Drivers){
                if(!Valid(d.Cell)||cells[d.Cell].Energy==0||(uint)d.Motor>=drivers.Length||drivers[d.Motor]!=null)
                    throw new InvalidDataException("Invalid motor owner");
                drivers[d.Motor]=d;
            }
        }
        foreach(var c in state.Cells)foreach(var p in c.Inbox)
            if(p.Sender is int source && (p.Value==0||!edges.ContainsKey((source,c.Id))))
                throw new InvalidDataException("Packet without a live synapse");
    }

    void Remove(List<McuCell> cells,List<CellEvent> log,int from,int to,string reason)
    {
        if(!edges.Remove((from,to)))return;
        if(--fanOut[from]==0)fanOut.Remove(from);
        Cancel(to,p=>p.Spike&&p.From==from,log);
        int purged=cells[to].PurgeSpike(from);
        log.Add(new(from,to,reason,0));
        if(purged>0)log.Add(new(from,to,"spike-purge",purged));
    }
    void Add(List<CellEvent> log,int from,int to,byte strength)
    {
        int n=fanOut.GetValueOrDefault(from);
        if(n>=Limit){log.Add(new(from,to,"synapse-full",strength));return;}
        edges.Add((from,to),strength);
        fanOut[from]=n+1;
        log.Add(new(from,to,"synapse-create",strength));
    }
    void Bind(int cell,LinkRequest op,List<CellEvent> log)
    {
        int m=op.Target;
        if((uint)m>=drivers.Length||drivers[m] is MotorDriver old&&old.Cell!=cell||
           op.Amount==0&&drivers[m]==null){
            log.Add(new(cell,cell,"motor-reject",m));
            return;
        }
        drivers[m]=op.Amount==0?null:new MotorDriver(m,cell,0);
        log.Add(new(cell,cell,op.Amount==0?"motor-release":"motor-connect",m));
    }

    internal void Publish(List<McuCell> cells,int n,List<CellEvent> log)
    {
        if(FixedWiring)return;
        // Only devices that executed at the beginning of this tick can
        // participate. A newborn starts on the following tick.
        bool Live(int i)=>(uint)i<n && !cells[i].Retired && cells[i].Kind==CellKind.Neuron;
        HashSet<int>? now=null;
        List<int>? writers=null;
        for(int i=0;i<n;i++){
            var c=cells[i];
            if(c.Retired)continue;
            if(c.Fired.HasValue)(now??=[]).Add(i);
            if(c.Proposals is { Count:>0 })(writers??=[]).Add(i);
        }
        // Only the pre-tick graph carries signals. Neither activity nor
        // congestion is a command to rewrite a connection.
        if(log.Any(e=>e.Kind=="retire")){
            Disconnect(cells,log);
            foreach(var (a,b) in edges.Keys.ToArray())
                if(!Live(a)||!Live(b))Remove(cells,log,a,b,"synapse-retire");
        }
        if(now!=null)foreach(var entry in edges){
            var (a,b)=entry.Key;
            if(cells[a].Fired is not byte v)continue;
            byte payload=(byte)((v*entry.Value+127)/255);
            if(payload!=0)Offer(new(a,b,"spike",payload),true,cells[a].Temporary,log);
        }
        Drain(cells,log);

        // Simultaneous emission creates both directions. Consecutive
        // emission creates earlier -> later. Preserve existing wire IDs.
        if(now!=null)foreach(int target in now.Order()){
            for(int src=Math.Max(0,target-Radius);src<=Math.Min(n-1,target+Radius);src++){
                if(src==target||(!now.Contains(src)&&!recent.Contains(src))||!Live(src)||
                   refused.Contains(new(src,target))||edges.ContainsKey((src,target))||cells[src].Peers.Contains(target))continue;
                if(fanOut.GetValueOrDefault(src)<Limit)
                    log.Add(new(src,target,"synapse-contact",recent.Contains(src)&&!now.Contains(src)?1:0));
                Add(log,src,target,Seed);
            }
        }
        if(now==null)recent.Clear();else recent=now;
        for(int m=0;m<drivers.Length;m++)
            if(drivers[m] is MotorDriver d && (!Live(d.Cell)||cells[d.Cell].Energy==0)){
                drivers[m]=null;
                log.Add(new(d.Cell,d.Cell,"motor-disconnect",m));
            }
        // Explicit operations follow automatic effects. Ascending addresses
        // break simultaneous claims, then the issuing VM's instruction order.
        if(writers!=null)foreach(int i in writers){
            foreach(var op in cells[i].Proposals!){
                int j=op.Target;
                if(op.Motor){
                    if(cells[i].Temporary){log.Add(new(i,i,"motor-reject",j));continue;}
                    if(cells[i].Energy==0)log.Add(new(i,i,"motor-reject",j));
                    else Bind(i,op,log);
                    continue;
                }
                if(!Live(j)||i==j){log.Add(new(i,i,"synapse-reject",j));continue;}
                var direction=new Direction(i,j);
                // Windows may initiate contact but cannot override a durable
                // address decision, remove a link or change its gain.
                if(cells[i].Temporary && (op.Amount==0 || refused.Contains(direction) || edges.ContainsKey((i,j)))){
                    log.Add(new(i,j,"synapse-protected",op.Amount));
                    continue;
                }
                if(op.Amount==0){
                    if(refused.Add(direction))log.Add(new(i,j,"synapse-block",0));
                    Remove(cells,log,i,j,"synapse-remove");
                }else if(edges.ContainsKey((i,j))){
                    edges[(i,j)]=op.Amount;
                    log.Add(new(i,j,"synapse-set",op.Amount));
                }else{
                    Add(log,i,j,op.Amount);
                    if(edges.ContainsKey((i,j)))refused.Remove(direction);
                }
            }
        }
        // LINK 0 may have purged queued data while other sources waited.
        // Settle all newly available credits before exposing a checkpoint.
        if(writers!=null)Drain(cells,log);
        for(int m=0;m<drivers.Length;m++)
            if(drivers[m] is MotorDriver d)drivers[m]=d with {Signal=cells[d.Cell].Actuator};
    }
}
