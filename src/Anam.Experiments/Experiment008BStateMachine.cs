namespace Anam.Experiments;
/// <summary>A single bounded conventional state machine with two cue channels; an offline reference, never VM feedback.</summary>
public sealed class Experiment008BStateMachine
{
    private readonly int[,] _state=new int[2,6]; // eligibility,evidence,window,cooldown,threshold,gate
    private readonly bool[] _present=[true,true];
    private readonly bool _code,_synapse,_data;
    /// <summary>Counts reference transitions; not comparable to VM instructions.</summary>
    public long Transitions {get;private set;}
    /// <summary>Initializes fixed permissions matching one experimental condition.</summary>
    public Experiment008BStateMachine(string condition){_code=condition is "SC" or "SSC" or "SSC_RENAMED";_synapse=condition is "SS" or "SSC" or "DATA" or "SSC_RENAMED";_data=condition=="DATA";for(int i=0;i<2;i++){_state[i,4]=4;_state[i,5]=1;}}
    /// <summary>Copies all bounded comparator state.</summary>
    public Experiment008BStateMachine Clone(){var c=new Experiment008BStateMachine(_data?"DATA":_code?(_synapse?"SSC":"SC"):_synapse?"SS":"S0");Array.Copy(_state,c._state,_state.Length);_present.CopyTo(c._present,0);c.Transitions=Transitions;return c;}
    /// <summary>Applies one delivered local input; true means a readout event one tick later.</summary>
    public bool Apply(int owner,int source)
    {
        Transitions++;if(!_present[owner])return false;
        if(source!=255 && source!=2){_state[owner,0]=3;return _state[owner,4]<3 && _state[owner,5]!=0;}
        if(source==2){if(_state[owner,0]>0){_state[owner,0]=0;_state[owner,1]=Math.Min(4,_state[owner,1]+1);}return false;}
        if(_state[owner,0]>0 && --_state[owner,0]==0)_state[owner,1]=Math.Max(0,_state[owner,1]-1);
        if(++_state[owner,2]==4){_state[owner,2]=0;if(_state[owner,3]>0)_state[owner,3]=0;else{_state[owner,3]=1;if(_code||_data)_state[owner,4]=4-_state[owner,1];if(_synapse)_state[owner,5]=_state[owner,1]>1?1:0;}}
        return false;
    }
    /// <summary>Expected local RAM prefix after an event.</summary>
    public byte[] Ram(int owner)=>Enumerable.Range(0,4).Select(i=>(byte)_state[owner,i]).ToArray();
    /// <summary>Expected threshold functional property.</summary>
    public int Threshold(int owner)=>_state[owner,4];
    /// <summary>Applies only the declared offline intervention to the comparator clone.</summary>
    public void Intervene(string kind,int positive)
    {
        for(int i=0;i<2;i++){
            if(kind=="ram")for(int j=0;j<4;j++)_state[i,j]=0;
            if(kind is "program" or "both" && !_data)_state[i,4]=4;
            if(kind is "synapse" or "both")_state[i,5]=1;
            if(kind=="data-config" && _data)_state[i,4]=4;
        }
        if(kind=="cut")_state[positive,5]=0;
        if(kind=="remove")_present[positive]=false;
    }
}
