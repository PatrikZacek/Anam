using System.Text.Json;
namespace Anam.Experiments;

/// <summary>Case-level fresh-instance replay; independent process replication is orchestrated separately.</summary>
public static class Experiment007EBatch
{
    /// <summary>Executes a declared seed across public tasks, or a distinct engineering-only panel.</summary>
    public static int Run(int seed,string directory,bool engineering=false)
    {
        var tasks=engineering?new[]{(First:(byte)0,Second:(byte)0)}:new[]{(First:(byte)6,Second:(byte)8),(First:(byte)6,Second:(byte)2),(First:(byte)14,Second:(byte)9)};
        return Execute(seed,directory,tasks,engineering?"no-publication":"full");
    }
    /// <summary>Executes a preregistered evaluator-only panel; policy inputs remain target-independent.</summary>
    public static int Execute(int seed,string directory,(byte First,byte Second)[] tasks,string condition="full")
    {
        Directory.CreateDirectory(directory);var rows=new List<JsonElement>();
        foreach(var task in tasks)foreach(var policy in Enum.GetValues<Experiment007EPolicy>())
        {
            var path=Path.Combine(directory,$"{task.First}-{task.Second}-{policy}.json.gz");
            var row=JsonSerializer.SerializeToElement(Experiment007ECaseRunner.Run(policy,seed,task.First,task.Second,path,condition));
            var replay=JsonSerializer.SerializeToElement(Experiment007ECaseRunner.Run(policy,seed,task.First,task.Second,path+".replay.gz",condition));
            if(row.GetProperty("TraceSha256").GetString()!=replay.GetProperty("TraceSha256").GetString())throw new InvalidOperationException("Fresh VM replay failed; stop before any further case");
            rows.Add(row);Console.WriteLine($"{seed} {task} {policy}: {row.GetProperty("Evaluations")} attempts; replay exact");
        }
        File.WriteAllText(Path.Combine(directory,"results.json"),JsonSerializer.Serialize(rows));return 0;
    }
    /// <summary>Engineering controls on constant outputs, never confirmatory targets.</summary>
    public static int Controls(string directory)
    {
        Directory.CreateDirectory(directory);var rows=new List<object>();
        foreach(var condition in new[]{"no-code","no-publication","no-reward","no-behavior","no-memory","no-recombination","scaffold"})
            rows.Add(Experiment007ECaseRunner.Run(Experiment007EPolicy.Behavior,12345,0,0,Path.Combine(directory,condition+".json.gz"),condition));
        File.WriteAllText(Path.Combine(directory,"results.json"),JsonSerializer.Serialize(rows));return 0;
    }
}
