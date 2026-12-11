using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Anam.Experiments;
namespace Anam.Cli;

/// <summary>One deterministic, cancellable preregistered batch; never updates policies after outcomes.</summary>
internal static class Experiment006FCommand
{
    public static async Task<int> RunAsync(CliOptions options)
    {
        using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(180));
        ConsoleCancelEventHandler handler=(_,e)=>{e.Cancel=true;deadline.Cancel();};
        Console.CancelKeyPress+=handler;
        using var process=Process.GetCurrentProcess();
        var cpu=process.TotalProcessorTime;
        var path=Path.GetFullPath(options.ReportFile ?? throw new ArgumentException("Explicit fresh report path required."));
        var tracePath=path.Replace("-results.json","-traces.json.gz",StringComparison.Ordinal);
        if(path==tracePath || File.Exists(path) || File.Exists(tracePath)) throw new InvalidOperationException("Fresh -results.json path required.");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var summaries=new List<object>(); string? error=null;
        try
        {
            using var freeze=JsonDocument.Parse(File.ReadAllText("docs/Experiment-006F-freeze.json"));
            foreach(var file in freeze.RootElement.GetProperty("Files").EnumerateArray())
            {
                using var input=File.OpenRead(file.GetProperty("Path").GetString()!);
                if(Convert.ToHexString(SHA256.HashData(input))!=file.GetProperty("Sha256").GetString()) throw new InvalidOperationException("Frozen source/configuration mismatch.");
            }
            var seedField=options.Phase=="transfer"?"SecondarySeeds":"PrimarySeeds";
            if(!freeze.RootElement.GetProperty(seedField).EnumerateArray().Any(s=>s.GetInt32()==options.Seed)) throw new InvalidOperationException("Seed not preregistered.");
            using var stream=File.Create(tracePath);
            using var gzip=new GZipStream(stream,CompressionLevel.SmallestSize);
            using var writer=new Utf8JsonWriter(gzip);
            writer.WriteStartObject();writer.WritePropertyName("Records");writer.WriteStartArray();
            var policies=new[]{"systematic","novelty","reuse","semantic"};
            var conditions=options.Phase=="controlled" ?
                new[]{("novelty","full",false),("reuse","full",false),("semantic","full",false),
                    ("semantic","no-memory",false),("semantic","no-recombination",false),("semantic","no-novelty",false),
                    ("semantic","aggregate-only",false),("semantic","full",true)} :
                policies.Select(p=>(p,"full",false)).ToArray();
            byte[] masks=options.Phase=="transfer"?[7,1,11,13]:[8,14,6,9];
            try
            {
                foreach(var mask in masks)
                foreach(var (strategy,condition,fitness) in conditions)
                {
                    Run(strategy,condition,fitness,mask,false);
                }
            }
            catch(Exception ex) when(ex is OperationCanceledException or InvalidOperationException)
            {error=ex.ToString();}
            finally {writer.WriteEndArray();writer.WriteEndObject();writer.Flush();}

            void Run(string strategy,string condition,bool fitness,byte mask,bool control)
            {
                deadline.Token.ThrowIfCancellationRequested();
                var indexed=options.Phase=="controlled";
                var start=process.TotalProcessorTime;
                Anam.Engine.NeuralMachine Create()=>indexed?Experiment006FNetwork.Create(strategy,options.Seed,condition,fitness):Experiment006ENetwork.Create(strategy,options.Seed,condition);
                var trace=new Experiment006ECaseRunner().Run(Create(),options.Phase,condition,strategy,options.Seed,mask,deadline.Token);
                var replay=new Experiment006ECaseRunner().Run(Create(),options.Phase,condition,strategy,options.Seed,mask,deadline.Token);
                if(JsonSerializer.Serialize(trace)!=JsonSerializer.Serialize(replay)) throw new InvalidOperationException("Independent case replay failed.");
                var audit=Experiment006FAudit.Measure(trace,indexed,fitness,deadline.Token);
                var metadata=new {Study=options.Phase,options.Seed,Mask=mask,Strategy=strategy,Condition=condition,
                    Retention=fitness?"fitness-diversity-v1":"fifo-006e",RandomSource=indexed?"counter-v1-domain1":"006e-original",IsCausalControl=control};
                writer.WriteStartObject();writer.WritePropertyName("Metadata");JsonSerializer.Serialize(writer,metadata);
                writer.WritePropertyName("Trace");JsonSerializer.Serialize(writer,trace with {ExactReplayVerified=true});
                writer.WritePropertyName("Audit");JsonSerializer.Serialize(writer,audit);writer.WriteEndObject();writer.Flush();
                process.Refresh();
                summaries.Add(new {Metadata=metadata,trace.Evidence.Summary,trace.Analysis,Audit=audit,
                    CandidateHashes=trace.Evidence.Attempts.Select(a=>a.CandidateSha256).ToArray(),
                    SuccessfulOrigins=trace.Origins.Where(o=>trace.Evidence.Attempts.Any(a=>a.Number==o.Candidate && a.Committed && a.TrainingScore==4)).ToArray(),
                    SuccessfulPrograms=trace.Evidence.Attempts.Where(a=>a.Committed && a.TrainingScore==4).ToArray(),
                    CpuMilliseconds=(process.TotalProcessorTime-start).TotalMilliseconds,WorkingSetBytes=process.WorkingSet64});
                Console.WriteLine($"006F {options.Phase} {options.Seed}/{mask} {strategy}/{condition}/{fitness}: {trace.Evidence.Summary.Metrics.Correct}/16");
                if(process.WorkingSet64>512L*1024*1024) throw new InvalidOperationException("Sampled 512 MiB memory ceiling.");
                // Relevant engineering/causal controls for each newly successful composition.
                if(!control && trace.Evidence.Summary.Passed && trace.Origins.LastOrDefault()?.Method=="recombination")
                    foreach(var c in new[]{"no-code","no-structure","no-feedback","teacher-only"}) Run(strategy,c,fitness,mask,true);
            }
        }
        catch(Exception ex) when(ex is OperationCanceledException or InvalidOperationException) {error=ex.ToString();}
        finally {Console.CancelKeyPress-=handler;}
        process.Refresh();
        string? hash=null;
        if(File.Exists(tracePath)){using var t=File.OpenRead(tracePath);hash=Convert.ToHexString(SHA256.HashData(t));}
        await File.WriteAllTextAsync(path,JsonSerializer.Serialize(new {Version="006F-v1",Status=error==null?"COMPLETED":"ENGINEERING_STOP",Error=error,
            options.Phase,options.Seed,Cases=summaries,CpuMilliseconds=(process.TotalProcessorTime-cpu).TotalMilliseconds,
            PeakWorkingSetBytes=process.PeakWorkingSet64,TraceSha256=hash},new JsonSerializerOptions{WriteIndented=true}));
        return error==null?0:2;
    }
}
