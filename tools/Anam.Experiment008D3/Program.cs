using System.Text.Json;
using Anam.Experiments;
if(args.Length!=4 || args[0] is not ("engineering" or "scientific") || !int.TryParse(args[1],out int index) || !new[]{"L","C","D","F","N","S"}.Contains(args[2]) || Directory.Exists(args[3])) throw new ArgumentException("engineering|scientific index condition NEW_DIRECTORY");
bool development=args[0]=="engineering";
if(index<0 || index>=(development?12:40)) throw new ArgumentOutOfRangeException(nameof(index));
if(!development && !File.Exists("docs/Experiment-008-D2-v3-freeze.json")) throw new InvalidOperationException("Prospective freeze required");
Directory.CreateDirectory(args[3]);
using var trace=new Experiment008C1BTrace(Path.Combine(args[3],"traces.jsonl.gz"));
var result=new Experiment008D3Case(index,args[2],development,trace).Run();
var json=JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true});
File.WriteAllText(Path.Combine(args[3],"results.json"),json);
return JsonSerializer.SerializeToElement(result).GetProperty("status").GetString()=="COMPLETE"?0:1;

