using Anam.Engine;
using Anam.Experiments;
using System.Text.Json;
namespace Anam.Tests;

/// <summary>Pre-scientific feasibility and mechanism checks using engineering labels only.</summary>
internal static class Experiment007ETests
{
    private static void Check(bool value,string name) { if(!value)throw new InvalidOperationException(name); }
    private static string Json(object o)=>JsonSerializer.Serialize(o);
    public static int RunAll()
    {
        var records=new List<object>();
        foreach(var policy in Enum.GetValues<Experiment007EPolicy>())
        {
            var code=Experiment007EScaffold.Compile(policy,12345);
            Console.WriteLine($"007-E {policy}: {code.Length} bytes");
            var left=Experiment007ENetwork.Create(policy,12345,publicationEnabled:false);
            var right=Experiment007ENetwork.Create(policy,12345,publicationEnabled:false);
            Experiment007DEvaluator.SetTraining(left,0,0);Experiment007DEvaluator.SetTraining(right,15,15);
            var first=0;
            for(var i=1;i<=256;i++)
            {
                var before=left.ReadMemory(3);
                Experiment007DRunner.Run(left,1);Experiment007DRunner.Run(right,1);
                var ram=left.ReadMemory(3);var pair=left.ReadCircuitAudit().Last().Programs!;
                for(var endpoint=0;endpoint<2;endpoint++)
                    Check(pair[endpoint].CodeHex==Convert.ToHexString(Experiment006DGrammar.Program(ram[138+3*endpoint],ram[139+3*endpoint],ram[140+3*endpoint])),"Independent canonical decoder oracle");
                if(first==0&&!ram.AsSpan(138,6).SequenceEqual(right.ReadMemory(3).AsSpan(138,6)))first=i;
                Check(ram[156]<=2,"Bounded archive occupancy");
                if(policy!=Experiment007EPolicy.Systematic && ram[152]==3)
                {
                    int Address(int slot)=>slot==0?171:188;
                    var parent=before.AsSpan(Address(ram[153]),6).ToArray();
                    parent[ram[155]]=before[Address(ram[154])+ram[155]];
                    Check(parent.SequenceEqual(ram.AsSpan(138,6).ToArray()),"Exact parent/donor provenance");
                }
            }
            Check((first>0)==(policy is Experiment007EPolicy.Fitness or Experiment007EPolicy.Behavior),"Feedback dependence only in adaptive policies");
            Experiment007EValidation.Verify(left);Experiment007EValidation.Verify(right);
            var neutral=Experiment007ENetwork.Create(policy,12345,feedbackEnabled:false,publicationEnabled:false);
            var altered=Experiment007ENetwork.Create(policy,12345,feedbackEnabled:false,publicationEnabled:false);
            Experiment007DEvaluator.SetTraining(neutral,0,0);Experiment007DEvaluator.SetTraining(altered,15,15);
            Experiment007DRunner.Run(neutral,16);Experiment007DRunner.Run(altered,16);
            Check(neutral.ReadMemory(3).SequenceEqual(altered.ReadMemory(3)),"No private-label leakage");
            var restored=neutral.CaptureCheckpoint().Restore();
            Experiment007DRunner.Run(neutral,16);Experiment007DRunner.Run(restored,16);
            Check(Json(neutral.ReadCircuitAudit())==Json(restored.ReadCircuitAudit())&&Json(neutral.CaptureCommunicationSnapshot())==Json(restored.CaptureCommunicationSnapshot()),"Exact snapshot restore");
            records.Add(new{Policy=policy.ToString(),ProgramBytes=code.Length,FirstFeedbackDivergence=first,Attempts=256,DecoderOracle=true,Provenance=true,LabelIsolation=true,Snapshot=true,
                LeftCandidates=left.ReadCircuitAudit().Select(a=>a.Programs).ToArray(),RightCandidates=right.ReadCircuitAudit().Select(a=>a.Programs).ToArray()});
        }
        File.WriteAllText("results/007e-engineering.json",Json(records));
        Console.WriteLine("PASS 007-E engineering: decoder, feedback counterfactuals, exact fragments, isolation and snapshots");
        return 0;
    }
}
