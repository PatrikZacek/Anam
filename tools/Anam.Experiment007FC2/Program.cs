using Anam.Experiments;
using System.Text.Json;
using System.Security.Cryptography;
if(args.Length is <6 or >7)throw new ArgumentException("configuration policy seed first-mask second-mask NEW-output-directory [ablation]");
var directory=args[5];if(Directory.Exists(directory))throw new IOException("Output exists");Directory.CreateDirectory(directory);
try
{
    object Run(string file)=>Experiment007FC2CaseRunner.Run(args[0],Enum.Parse<Experiment007EPolicy>(args[1]),int.Parse(args[2]),byte.Parse(args[3]),byte.Parse(args[4]),Path.Combine(directory,file),args.Length==7?args[6]:"full");
    var first=Run("trace.json.gz");GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();var fresh=Run("fresh.json.gz");
    string Hash(string name){using var stream=File.OpenRead(Path.Combine(directory,name));return Convert.ToHexString(SHA256.HashData(stream));}
    if(Hash("trace.json.gz")!=Hash("fresh.json.gz"))throw new InvalidOperationException("Fresh VM exact replay mismatch");
    using var output=new FileStream(Path.Combine(directory,"result.json"),FileMode.CreateNew);JsonSerializer.Serialize(output,new{Primary=first,Fresh=fresh,FreshReplayExact=true});return 0;
}
catch(Exception ex)
{
    using var failure=new FileStream(Path.Combine(directory,"failure.json"),FileMode.CreateNew);JsonSerializer.Serialize(failure,new{Status="ENGINEERING_OR_RESOURCE_BLOCKED",Error=ex.ToString()});Console.Error.WriteLine(ex);return 2;
}
