using Anam.Engine;
using Anam.Experiments;
using System.Text.Json;
namespace Anam.Tests;

/// <summary>Prospective target-independent C2 matched-control and resource validation.</summary>
public static class Experiment007FC2Tests
{
    /// <summary>Runs only engineering fixtures; no confirmatory labels or seeds.</summary>
    public static int RunAll()
    {
        void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
        var oldCell=new GlialDomain(0,1); var newCell=new Experiment007FC2GlialDomain(0,1);
        for(ushort i=1;i<=256;i++)
        {
            var observation=new GlialObservation(1,i,true,true,(uint)i, i%3==0?(byte)3:(byte)1,(byte)(i%5),0);
            Check(JsonSerializer.Serialize(oldCell.Update(observation))==JsonSerializer.Serialize(newCell.Update(observation)),"Primary cell exactly C1 including nonzero eligibility");
            var restored=Experiment007FC2GlialDomain.Restore(newCell.Snapshot());
            Check(restored.Snapshot().SequenceEqual(newCell.Snapshot()),"Nonzero cell restore");
        }
        var fixture=new GlialObservation(1,1,true,true,1,1,1,0);
        Check(!new Experiment007FC2GlialDomain(0,1).Update(fixture,disableStability:true).Signal.Protect,"Disabled stability");
        var immortal=new Experiment007FC2GlialDomain(0,1);immortal.Update(fixture);
        for(ushort i=2;i<=256;i++)Check(immortal.Update(fixture with {Candidate=i,Active=false,Ready=false},disableDecay:true,disableExpiry:true).Signal.Protect,"Bounded persistent ablation protection");
        foreach (var policy in new[]{Experiment007EPolicy.Recency,Experiment007EPolicy.Fitness,Experiment007EPolicy.Behavior})
        {
            foreach (var endpoint in new[]{false,true}) foreach (var seed in new[]{0,1,12345,65535})
            {
                var code=Experiment007FC2Scaffold.Compile(policy,seed,publicationEnabled:false,endpointRetention:endpoint);
                Check(code.Length<=4096,"Code cap");
                if(endpoint) Check(code.SequenceEqual(Experiment007FC1Scaffold.Compile(policy,seed,publicationEnabled:false)),"B/C/D unchanged C1 bytes");
                var probe=new Experiment007FC2Probe(code); probe.MaximumTrialChargeFixture();
                int maxFirst=0,maxSecond=0;
                for(int i=0;i<256;i++)
                {
                    probe.Staged.Clear(); maxFirst=Math.Max(maxFirst,probe.Run());
                    Check(probe.Ram[253]==1,"Trial phase complete");
                    for(int row=0;row<8;row++)probe.Ram[208+row*5]=7;
                    maxSecond=Math.Max(maxSecond,probe.Run(endpoint?(byte)(i%8):(byte)0));
                    Check(probe.Ram[253]==0&&probe.Staged.Count==2,"Complete attempt and two stages");
                    for(int e=0;e<2;e++)Check(probe.Staged[e].SequenceEqual(Experiment006DGrammar.Program(probe.Ram[138+3*e],probe.Ram[139+3*e],probe.Ram[140+3*e])),"Exact VM bytes");
                }
                Console.WriteLine($"RESOURCE {policy} endpoint={endpoint} seed={seed} code={code.Length} maximumChargedFirst={maxFirst} maximumSecond={maxSecond}");
            }
            var sessions=new List<Experiment007FC2Session>();
            foreach(var config in new[]{"A","B","C","D"})
            {
                var m=Experiment007FC2Network.Create(policy,12345,feedbackEnabled:false,publicationEnabled:false,endpointRetention:config!="A");
                m.Environment.SetJointCircuitTraining((from x in new byte[]{0,1} from y in new byte[]{0,1} select new JointCircuitTrainingCase([new(0,x),new(2,y)],[0,0])).ToArray());
                var session=new Experiment007FC2Session(m,config=="C"?GlialMode.Active:config=="D"?GlialMode.Sham:GlialMode.EndpointOnly);
                for(int i=0;i<256;i++)
                {
                    var before=m.ReadMemory(3); session.Step();var after=m.ReadMemory(3);
                    Check(after[156]<=2,"Bounded archive");
                    if(after[152]==3)
                    {
                        var expected=before.AsSpan(after[153]==0?171:188,6).ToArray();int e=after[155]/3;
                        before.AsSpan((after[154]==0?171:188)+3*e,3).CopyTo(expected.AsSpan(3*e));
                        Check(expected.SequenceEqual(after.AsSpan(138,6).ToArray()),"Matched whole-endpoint operator");
                    }
                }
                Experiment007EValidation.Verify(m); sessions.Add(session);
            }
            Check(JsonSerializer.Serialize(sessions[1].Machine.ReadAudit())==JsonSerializer.Serialize(sessions[3].Machine.ReadAudit()),"B/D exact decisions");
            Check(sessions[1].Machine.ReadMemory(3).SequenceEqual(sessions[3].Machine.ReadMemory(3)),"B/D RAM");
            Check(sessions[3].RegulatoryUpdates==512&&sessions[1].RegulatoryUpdates==0,"Sham overhead");
            Console.WriteLine($"PASS matched controls {policy}");
        }
        foreach(var ablation in new[]{"zero-eligibility","no-stability","no-expiry-decay","scrambled-local","no-recombination","no-reward","no-code","neutral-scaffold"})
        {
            var m=Experiment007FC2Network.Create(Experiment007EPolicy.Recency,12345,condition:ablation=="no-recombination"?ablation:"full",feedbackEnabled:false,publicationEnabled:false,editingEnabled:ablation!="no-code");
            var session=new Experiment007FC2Session(m,GlialMode.Active,ablation);
            var field=typeof(Experiment007FC2Session).GetField("_cells",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!;
            var cells=(Experiment007FC2GlialDomain[])field.GetValue(session)!;cells[0].Update(fixture);
            var restore=session.CaptureCheckpoint();var copy=restore();session.Step();copy.Step();
            Check(JsonSerializer.Serialize(session.ReadAudit())==JsonSerializer.Serialize(copy.ReadAudit()),"Session nonzero eligibility snapshot "+ablation);
            Check(session.Machine.ReadMemory(3).SequenceEqual(copy.Machine.ReadMemory(3)),"Session continuation "+ablation);
        }
        return 0;
    }
}
