namespace Anam.Cells;

public readonly record struct Direction(int Source, int Target);
public readonly record struct Flight(int From, int To, byte Value, bool Spike, bool Temporary);

// One output latch per directed channel. A pending transfer owns its place
// until the destination grants credit. A busy write is NOT a second transfer.
internal sealed partial class SynapticMedium
{
    readonly Dictionary<int,Queue<Flight>> waiting = [];
    readonly HashSet<(int From,int To,bool Spike)> occupied = [];
    readonly List<int> active = [];
    readonly HashSet<Direction> refused = [];
    internal void Offer(CellEvent e, bool spike, bool temporary, List<CellEvent> log)
    {
        if(!occupied.Add((e.From,e.To,spike))){
            log.Add(e with { Kind=spike?"spike-busy":"wire-busy" });
            return;
        }
        if(!waiting.TryGetValue(e.To,out var queue))waiting.Add(e.To,queue=new());
        if(queue.Count==0)active.Add(e.To);
        queue.Enqueue(new(e.From,e.To,checked((byte)e.Value),spike,temporary));
        log.Add(e with{Kind=spike?"spike-issued":"wire-issued"});
    }

    // Serve older reservations before accepting new requests at this barrier.
    // Order within each destination survives checkpoints and sparse reads.
    internal void Drain(List<McuCell> cells,List<CellEvent> log)
    {
        int kept=0;
        for(int i=0;i<active.Count;i++){
            int id=active[i];
            var dest=cells[id];
            var queue=waiting[id];
            while(dest.FreeInbox>0 && queue.TryDequeue(out var p)){
                occupied.Remove((p.From,p.To,p.Spike));
                bool delivered=p.Spike?dest.ReceiveSpike(p.From,p.Value):dest.Deliver(p.From,p.Value);
                if(!delivered)throw new InvalidOperationException("Reserved credit disappeared");
                log.Add(new(p.From,p.To,p.Spike?"spike":"signal",p.Value));
                if(p.Spike && p.Temporary)log.Add(new(p.From,p.To,"temporary-delivery",p.Value));
            }
            if(queue.Count!=0)active[kept++]=id;
        }
        active.RemoveRange(kept,active.Count-kept);
    }

    void Cancel(int id,Predicate<Flight> remove,List<CellEvent> log)
    {
        if(!waiting.TryGetValue(id,out var queue)||queue.Count==0)return;
        for(int i=queue.Count;i>0;i--){
            var p=queue.Dequeue();
            if(remove(p)){
                occupied.Remove((p.From,p.To,p.Spike));
                log.Add(new(p.From,p.To,"transmit-cancel",p.Value));
            }else queue.Enqueue(p);
        }
        if(queue.Count==0)active.Remove(id);
    }
    void Disconnect(List<McuCell> cells,List<CellEvent> log)
    {
        refused.RemoveWhere(d=>cells[d.Source].Retired||cells[d.Target].Retired);
        foreach(int id in active.ToArray())
            Cancel(id,p=>cells[p.To].Retired||cells[p.From].Retired,log);
    }

    void RestoreTransport(MediumImage image,List<McuCell> cells,long tick)
    {
        bool Valid(int k)=>(uint)k<cells.Count&&!cells[k].Retired;
        if(image.Blocked==null||image.Pending==null||
           (image.FixedWiring||tick==0)&&(image.Blocked.Length!=0||image.Pending.Length!=0))
            throw new InvalidDataException("Invalid transport state");
        foreach(var d in image.Blocked){
            if(!Valid(d.Source)||!Valid(d.Target)||d.Source==d.Target||
               cells[d.Source].Kind!=CellKind.Neuron||cells[d.Target].Kind!=CellKind.Neuron||
               edges.ContainsKey((d.Source,d.Target))||!refused.Add(d))
                throw new InvalidDataException("Invalid disconnected link");
        }
        foreach(var p in image.Pending){
            if(!Valid(p.From)||!Valid(p.To)||p.From==p.To||cells[p.To].FreeInbox!=0||
               (p.Spike?p.Value==0||!edges.ContainsKey((p.From,p.To)):!cells[p.From].Peers.Contains(p.To))||
               !occupied.Add((p.From,p.To,p.Spike)))throw new InvalidDataException("Invalid transmission");
            if(!waiting.TryGetValue(p.To,out var queue)){
                waiting.Add(p.To,queue=new());
                active.Add(p.To);
            }
            queue.Enqueue(p);
        }
    }
}
