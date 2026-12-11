using Anam.Experiments;
using Anam.Engine;
using System.Text.Json;
if(args.Length==1&&args[0]=="preflight") {
    foreach(var policy in new[]{Experiment007EPolicy.Recency,Experiment007EPolicy.Fitness,Experiment007EPolicy.Behavior})foreach(bool revised in new[]{false,true}) {
        var machine=revised?Experiment007FANetwork.Create(policy,12345,feedbackEnabled:false,publicationEnabled:false):Experiment007ENetwork.Create(policy,12345,feedbackEnabled:false,publicationEnabled:false);
        Experiment007DRunner.Run(machine,256);Experiment007EValidation.Verify(machine);
        if(machine.GetStatistics().Faults!=0||machine.ReadMemory(3)[136]!=1)throw new Exception("Preflight failed");
        Console.WriteLine($"PASS label-free {policy} revised={revised}; 256 attempts, isolation/provenance, code={machine.ReadProgram(3).Length}");
    }
    return 0;
}
if(args.Length!=6)throw new ArgumentException("generator policy seed first second output-directory");
var directory=args[5];Directory.CreateDirectory(directory);
try {
    var row=Experiment007FBCaseRunner.Run(Enum.Parse<Experiment007EPolicy>(args[1]),int.Parse(args[2]),byte.Parse(args[3]),byte.Parse(args[4]),Path.Combine(directory,"trace.json.gz"),args[0]=="Revised");
    using var file=new FileStream(Path.Combine(directory,"result.json"),FileMode.CreateNew);JsonSerializer.Serialize(file,row);return 0;
} catch(Exception ex) {
    using var file=new FileStream(Path.Combine(directory,"failure.json"),FileMode.CreateNew);JsonSerializer.Serialize(file,new{Status="ENGINEERING_OR_RESOURCE_BLOCKED",Exception=ex.ToString()});Console.Error.WriteLine(ex);return 2;
}
