using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Anam.Experiments;
/// <summary>Environment-only schedule and target generation; no evaluator state is supplied to learners.</summary>
public sealed class Experiment008C2Schedule(int index,bool development=false)
{
    /// <summary>New domain, disjoint from all C1/C1B histories.</summary>
    public string Domain=>$"ANAM-008C2-v1/{(development?"engineering":"confirmatory")}/{index}";
    /// <summary>Whole-history seed, extracted without platform endianness dependence.</summary>
    public uint Seed=>BinaryPrimitives.ReadUInt32LittleEndian(SHA256.HashData(Encoding.UTF8.GetBytes(Domain)));
    /// <summary>One of four exactly prespecified schedule families.</summary>
    public int Family=>development?index%4:index/10;
    /// <summary>Private environmental target, never an input bit to any learner.</summary>
    public bool Expected(string stage,int context,int cue)=>cue==((int)(Seed>>31)^(context==2&&stage!="E"?1:0));
    /// <summary>Exact stimulus timing relative to a retained instance; all phase choices are in this environment.</summary>
    public Experiment008C2Event[] Events(long start,string stage,int i,bool shuffled=false,bool swap=false,bool removeOutcome=false)
    {
        int context=stage=="A"?1:stage=="C"?(Family==0?1+i/4:1+i%2):2;
        int cue=stage=="C"?(Family==0?i%2:(i/2)%2):(Family==0?i/4:i%2);
        cue^=(int)(Seed&1);
        int phase=Family>=2?(int)((Seed>>(i%8*2))&3):0;
        int gap=Family==2?new[]{3,7,11}[(int)((Seed>>(i%8*2))%3)]:3;
        long contextTick=start+1+phase,cueTick=contextTick+gap;
        var events=new List<Experiment008C2Event>{new(contextTick,6,(byte)context),new(cueTick,swap?1-cue:cue,3)};
        bool outcome=development?(index==3||(i/4+(stage=="E"?1:0))%2==0):Expected(stage,context,cue);
        if(outcome&&!removeOutcome)events.Add(new(shuffled?start+32+phase:cueTick+4,2,1));
        if(Family==3)events.Add(new(start+2,7,9));
        return events.OrderBy(e=>e.Tick).ToArray();
    }
    /// <summary>Structural checks only: never executes any learner on confirmatory data.</summary>
    public void Validate()
    {
        foreach(string stage in new[]{"A","B","C","E","F"})
        {
            var pairs=Enumerable.Range(0,8).Select(i=>Events(0,stage,i)).ToArray();
            if(pairs.Any(p=>p.Any(e=>e.Tick<1||e.Tick>36)))throw new InvalidOperationException("Slot outside bounded schedule");
            if(pairs.SelectMany(p=>p).Count(e=>e.Port==0)!=4||pairs.SelectMany(p=>p).Count(e=>e.Port==1)!=4)throw new InvalidOperationException("Unbalanced cues");
            if(stage=="C")foreach(int context in new[]{1,2})foreach(int cue in new[]{0,1})if(pairs.Count(p=>p.Any(e=>e.Port==6&&e.Value==context)&&p.Any(e=>e.Port==cue))!=2)throw new InvalidOperationException("Unbalanced context/cue grid");
        }
    }
}
