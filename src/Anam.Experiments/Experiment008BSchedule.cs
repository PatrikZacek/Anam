namespace Anam.Experiments;
/// <summary>Precomputed, count-matched temporal schedules. Contains no online learner decisions.</summary>
public static class Experiment008BSchedule
{
    /// <summary>All registered exposure types.</summary>
    public static readonly string[] Modes=["paired","shuffled","neutral","rest"];
    /// <summary>Constructs 24 opportunities, twelve of each cue, with balanced phase-by-gap combinations.</summary>
    public static Experiment008BOpportunity[] Block(int seed,int block,string mode)
    {
        if(!Modes.Contains(mode)||block is <0 or >1)throw new ArgumentException("Invalid schedule selection.");
        var random=new Experiment008BRandom(unchecked((uint)seed ^ (uint)(block+1)*0x9E3779B9u));
        var cues=Enumerable.Range(0,24).Select(i=>i%2).ToArray();random.Shuffle(cues);
        var combinations=Enumerable.Range(0,12).ToArray();random.Shuffle(combinations);
        var counts=new int[2];int positive=(seed&1)^block;
        var result=cues.Select((cue,index)=>{int combo=combinations[counts[cue]++];int offset=1+combo/3,gap=new[]{2,6,10}[combo%3];
            int? outcome=cue==positive && mode=="paired" ? offset+gap:null;
            return new Experiment008BOpportunity(index,cue,offset,gap,outcome);}).ToArray();
        if(mode=="shuffled"){
            var slots=Enumerable.Range(0,24).ToArray();random.Shuffle(slots);
            var outcomes=result.Where(x=>x.Cue==positive).Select(x=>25+((x.CueOffset+x.Gap-25)%4+4)%4).ToArray();random.Shuffle(outcomes);
            for(int i=0;i<12;i++)result[slots[i]]=result[slots[i]] with {OutcomeOffset=outcomes[i]};
        }
        return result;
    }
    /// <summary>Validates counts, exact shuffled exclusion and phase balance without executing a learner.</summary>
    public static void Verify(int seed)
    {
        for(int block=0;block<2;block++){
            var paired=Block(seed,block,"paired");var shuffled=Block(seed,block,"shuffled");
            if(paired.Length!=24||paired.Count(x=>x.OutcomeOffset.HasValue)!=12||shuffled.Count(x=>x.OutcomeOffset.HasValue)!=12)throw new InvalidOperationException("Unmatched events.");
            for(int i=0;i<24;i++)if(paired[i].Cue!=shuffled[i].Cue||paired[i].CueOffset!=shuffled[i].CueOffset||paired[i].Gap!=shuffled[i].Gap)throw new InvalidOperationException("Control changed cue input.");
            foreach(int cue in new[]{0,1})if(paired.Where(x=>x.Cue==cue).Select(x=>(x.CueOffset,x.Gap)).Distinct().Count()!=12)throw new InvalidOperationException("Unbalanced cue timing.");
            foreach(int phase in Enumerable.Range(0,4))if(paired.Count(x=>x.OutcomeOffset%4==phase)!=shuffled.Count(x=>x.OutcomeOffset%4==phase))throw new InvalidOperationException("Unmatched outcome clock phases.");
            foreach(var item in shuffled.Where(x=>x.OutcomeOffset.HasValue)){
                int arrival=item.CueOffset+1;int expiration=Enumerable.Range(arrival,20).Where(t=>t%4==0).Take(3).Last();
                if(item.OutcomeOffset!.Value+1<=expiration || item.OutcomeOffset.Value+1>=41)throw new InvalidOperationException("Accidental temporal pairing.");
            }
        }
    }
}
