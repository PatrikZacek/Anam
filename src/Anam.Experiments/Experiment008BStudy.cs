using System.Text.Json;
namespace Anam.Experiments;
/// <summary>Seed-isolated study entry points; output directories are exclusive and cancellation is bounded.</summary>
public static class Experiment008BStudy
{
    /// <summary>Five primary mechanisms plus a secondary ID-equivariance control.</summary>
    public static readonly string[] Conditions=["S0","SS","SC","SSC","DATA","SSC_RENAMED"];
    /// <summary>Runs one independent history across matched conditions; no interpretation is fed back.</summary>
    public static void RunSeed(int seed,string output,bool preflight=false)
    {
        if(!preflight && seed is <800100 or >800139)throw new ArgumentOutOfRangeException(nameof(seed));
        if(Directory.Exists(output))throw new IOException("Output directory already exists.");Directory.CreateDirectory(output);
        using var cancellation=new CancellationTokenSource(TimeSpan.FromSeconds(170));using var trace=new Experiment008BTrace(Path.Combine(output,"traces.jsonl.gz"));
        var results=new List<Experiment008BCaseResult>();
        foreach(string mode in Experiment008BSchedule.Modes)foreach(string condition in Conditions){cancellation.Token.ThrowIfCancellationRequested();results.Add(new Experiment008BCase(seed,mode,condition,trace,cancellation.Token).Run());}
        using var file=new FileStream(Path.Combine(output,"results.json"),FileMode.CreateNew);JsonSerializer.Serialize(file,new{version="008B-v1",seed,preflight,cases=results});
    }
    /// <summary>Exports every exact registered schedule without executing any VM.</summary>
    public static void ExportSchedules(string file)
    {
        using var stream=new FileStream(file,FileMode.CreateNew);JsonSerializer.Serialize(stream,Enumerable.Range(800100,40).Select(seed=>new{seed,blocks=Enumerable.Range(0,2).Select(block=>new{block,modes=Experiment008BSchedule.Modes.Select(mode=>new{mode,opportunities=Experiment008BSchedule.Block(seed,block,mode)})})}));
    }
}
