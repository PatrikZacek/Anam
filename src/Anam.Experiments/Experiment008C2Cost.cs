namespace Anam.Experiments;
/// <summary>One retained ledger per complete case, including every detached branch and fresh control.</summary>
public sealed class Experiment008C2Cost(bool fsm)
{
    /// <summary>Deliveries, VM instructions or FSM transitions, audit records, framing evidence.</summary>
    public long[] Total {get;}=new long[4];
    /// <summary>Separate live/trajectory/endpoint/causal/robustness costs.</summary>
    public SortedDictionary<string,long[]> Categories {get;}=new(StringComparer.Ordinal);
    /// <summary>Charges before the next operation, without any reset or discarded record.</summary>
    public void Add(string category,long deliveries,long work,int audit)
    {
        if(!Categories.TryGetValue(category,out var row))Categories[category]=row=new long[4];
        long[] delta=[deliveries,work,audit,1];for(int i=0;i<4;i++){row[i]+=delta[i];Total[i]+=delta[i];}
        if(Total[0]>8192||Total[1]>(fsm?8192:2000000)||Total[2]+Total[3]>200000)throw new InvalidOperationException("Whole-case resource budget exceeded: "+string.Join(',',Total));
    }
}
