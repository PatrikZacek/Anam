namespace Anam.Experiments;
/// <summary>Versioned deterministic xorshift32 used only to prepare external schedules.</summary>
public sealed class Experiment008BRandom(uint seed)
{
    private uint _state=seed==0?1:seed;
    /// <summary>Returns the next unsigned value.</summary>
    public uint Next(){uint x=_state;x^=x<<13;x^=x>>17;x^=x<<5;return _state=x;}
    /// <summary>Deterministic Fisher-Yates permutation.</summary>
    public void Shuffle<T>(T[] values){for(int i=values.Length-1;i>0;i--){int j=(int)(Next()%(uint)(i+1));(values[i],values[j])=(values[j],values[i]);}}
}
