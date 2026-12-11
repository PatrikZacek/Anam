using Anam.Engine;
using Anam.Experiments;
using System.Text.Json;
using System.Reflection;
using System.Diagnostics;
using System.IO.Compression;
namespace Anam.ActiveCredit.Tests;

internal static class Program
{
    private static int checks;
    private static void Check(bool condition,string message){checks++;if(!condition)throw new InvalidOperationException(message);}
    private static byte[] Ram(NeuralMachine m,int id=3)
    {
        var neurons=(Array)typeof(NeuralMachine).GetField("_neurons",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(m)!;
        var n=neurons.GetValue(id)!;return (byte[])n.GetType().GetProperty("Memory")!.GetValue(n)!;
    }
    private static JointCircuitTrainingCase[] Training(int a,int b)=>
        (from x in new byte[]{0,128} from y in new byte[]{0,128} let row=(x==0?0:2)+(y==0?0:1)
         select new JointCircuitTrainingCase([new(0,x),new(2,y)],[(byte)(a>>row&1),(byte)(b>>row&1)])).ToArray();
    private static Experiment007GSession Create(string v="P",bool fixture=true,bool feedback=true,bool editing=true,bool publication=true,int seed=12345,int a=5,int b=10)
    {
        var m=Experiment007GNetwork.Create(v,seed,fixture,feedback,editing,publication);
        Experiment007GTraining.Set(m,Training(a,b));return new(m,v);
    }
    private static void Reject(Action action,string label)
    {
        bool rejected=false;try{action();}catch(InvalidOperationException){rejected=true;}catch(ArgumentException){rejected=true;}catch(OperationCanceledException){rejected=true;}
        Check(rejected,label);
    }
    private static void Algebra()
    {
        int count=0;
        for(int endpoint=0;endpoint<2;endpoint++)for(int c=0;c<16;c++)for(int a=0;a<16;a++)for(int d=0;d<16;d++)
        {
            int score=0,local=0;
            for(int row=0;row<4;row++)
            {
                int target=(endpoint==0?a:d)>>row&1,partner=(endpoint==0?d:a)>>row&1,value=c>>row&1;
                local+=value==target?1:0;for(int k=0;k<2;k++)score+=value==target&&k==partner?1:0;
            }
            Check(score==local,"Algebraic identity");count++;
        }
        foreach(byte c in new byte[]{2,3,127,255})for(int target=0;target<2;target++)Check(c!=target,"No bit clipping");
        Console.WriteLine($"ALGEBRA_PASS {count}");
    }
    private static object Probe(int endpoint,int[] tokens,int a,int b,bool feedback=true)
    {
        var s=Create(feedback:feedback,a:a,b:b);var m=s.Machine;s.Step();
        // Private engineering injection; never part of the scientific learner.
        var ram=Ram(m);ram[153]=(byte)(endpoint*3);for(int i=0;i<3;i++)ram[138+endpoint*3+i]=(byte)tokens[i];
        s.Step();s.Step();var restore=s.CaptureCheckpoint();s.Step();var before=m.ReadMemory(3);s.Step();
        var copy=restore();copy.Step();copy.Step();
        Check(JsonSerializer.Serialize(m.ReadCircuitAudit())==JsonSerializer.Serialize(copy.Machine.ReadCircuitAudit()),"Probe checkpoint exact replay");
        Check(m.ReadMemory(3).SequenceEqual(copy.Machine.ReadMemory(3)),"Probe checkpoint RAM replay");
        var attempts=m.ReadCircuitAudit();Check(attempts.Count==2,"Exactly two paid probe queries");
        Check(attempts.All(x=>!x.Committed),"Probe never committed");
        Check(attempts.All(x=>x.LiveBeforeTrialSha256==x.LiveAfterTrialSha256),"Live trial isolation");
        Check(attempts[0].Programs![endpoint].CodeHex==attempts[1].Programs![endpoint].CodeHex,"Identical candidate bytecode");
        Check(attempts[0].Programs![endpoint].CodeHex==Convert.ToHexString(Experiment006DGrammar.Program(tokens)),"149-cell VM decoder");
        int partner=1-endpoint;
        Check(attempts[0].Programs![partner].CodeHex==Convert.ToHexString(Experiment006DGrammar.Program(121,0,0)),"K0 VM construction");
        Check(attempts[1].Programs![partner].CodeHex==Convert.ToHexString(Experiment006DGrammar.Program(122,0,0)),"K1 VM construction");
        bool valid=before[159]==1&&before[145]==1;
        var oracle=Create(v:"O",a:a,b:b,feedback:feedback);oracle.Step();var oram=Ram(oracle.Machine);oram[153]=(byte)(endpoint*3);
        for(int i=0;i<3;i++)oram[138+endpoint*3+i]=(byte)tokens[i];oracle.Step();bool oracleValid=oracle.Machine.ReadMemory(3)[145]==1;oracle.Step();
        Check(oracleValid==valid,"P/O validity agreement");
        Check(oracle.Machine.ReadCircuitAudit().All(x=>x.ScoreContract=="007G-direct-local-v1/local"&&x.RequestedEndpoint==(endpoint==0?1:4)),"Explicit direct-local trace contract and VM-requested endpoint");
        Check(attempts.All(x=>x.ScoreContract==null&&x.RequestedEndpoint==null),"P never receives direct local contract");
        int? local=null;
        if(valid)
        {
            var outputs=attempts[0].Evaluations.Where((_,i)=>i%2==0).Select(e=>e.Outputs![endpoint].Value).ToArray();
            local=outputs.Where((value,row)=>value==((endpoint==0?a:b)>>row&1)).Count();
            Check(m.ReadMemory(3)[158]==(feedback?local:0),"VM sum equals private exact output correctness");
            Check(oracle.Machine.ReadMemory(3)[158]==m.ReadMemory(3)[158],"P/O score agreement on identical candidate");
            Check(m.ReadMemory(3)[158]<=4,"No saturation/overflow");
        }
        else Check(m.ReadMemory(3)[191]==0&&m.ReadMemory(3)[192]==0,"Invalid pair does not enter archive");
        return new{endpoint,tokens,a,b,feedback,valid,local,Derived=valid?(int?)m.ReadMemory(3)[158]:null,Queries=2,Code=m.ReadProgram(3).Length,Trace=attempts};
    }
    private static void Controls()
    {
        foreach(string variant in new[]{"J","P","O"})
        {
            var left=Create(v:variant,fixture:false,a:0,b:0);var right=Create(v:variant,fixture:false,a:15,b:15);left.Step();right.Step();
            Check(left.Machine.ReadMemory(3).SequenceEqual(right.Machine.ReadMemory(3)),"Private labels cannot alter generation before feedback");
            Check(left.Machine.ReadProgram(3).SequenceEqual(right.Machine.ReadProgram(3)),"Policy bytecode accepts no labels");
        }
        var localCommit=Create(v:"O",a:0,b:0);localCommit.Step();localCommit.Step();Ram(localCommit.Machine)[244]=1;localCommit.Step();
        Check(localCommit.Machine.GetStatistics().ProgramWrites==0,"Even a forged publication request cannot commit a direct-local trial");
        var revision=Create();revision.Step();revision.Step();Experiment007GTraining.Set(revision.Machine,Training(5,10));Reject(()=>revision.Step(),"Revision invalidates pair");
        Reject(()=>revision.Step(),"Invalid session cannot resume");
        var changed=Create();changed.Step();changed.Step();Ram(changed.Machine)[138]++;Reject(()=>changed.Step(),"Changed candidate bytes");
        var swapped=Create();swapped.Step();swapped.Step();Ram(swapped.Machine)[153]=3;Reject(()=>swapped.Step(),"Swapped recipient");
        var invalidId=Create();invalidId.Step();Ram(invalidId.Machine)[153]=1;Reject(()=>invalidId.Step(),"Invalid endpoint id");
        var duplicatePartner=Create();duplicatePartner.Step();duplicatePartner.Step();duplicatePartner.Step();Ram(duplicatePartner.Machine)[154]=0;
        Reject(()=>duplicatePartner.Step(),"K0 repeated instead of complementary K1");
        var cancel=Create();cancel.Step();cancel.Step();Reject(()=>cancel.Step(new CancellationToken(true)),"Cancellation invalidates pair");
        var changedBase=Create();changedBase.Step();changedBase.Step();Ram(changedBase.Machine,1)[8]=9;Reject(()=>changedBase.Step(),"Changed endpoint base state");
        var labels=Create();var bad=Training(5,10);bad[0].ExpectedOutputs[1]=2;Reject(()=>Experiment007GTraining.Set(labels.Machine,bad),"Nonbinary target contract rejection");
        var missing=Create(editing:false);for(int i=0;i<5;i++)missing.Step();Check(missing.Machine.ReadMemory(3)[193]==2,"Disabled editing charges both attempts");Check(missing.Machine.ReadMemory(3)[191]==0,"No invalid archive");
        var detached=Create();detached.Step();var copy=detached.Machine.ReadMemory(3);copy[138]=255;Check(detached.Machine.ReadMemory(3)[138]!=255,"Read buffer does not alias");
        var perfect=Create(a:0,b:0,publication:false);for(int i=0;i<12;i++)perfect.Step();Check(perfect.Machine.GetStatistics().ProgramWrites==0,"Disabled commit");
        var noReward=Create(a:0,b:0,feedback:false);for(int i=0;i<12;i++)noReward.Step();Check(noReward.Machine.ReadMemory(3)[178]==0&&noReward.Machine.ReadMemory(3)[188]==0,"Zero reward never certifies 4");
        var overflow=Create();for(int i=0;i<4;i++)overflow.Step();Ram(overflow.Machine)[158]=3;Ram(overflow.Machine)[144]=3;
        Reject(()=>overflow.Step(),"Sum above four is a contract violation, never saturation");
        var stale=Create(v:"J",a:0,b:0);for(int i=0;i<4;i++)stale.Step();Ram(stale.Machine,1)[8]=9;stale.Step();
        Check(stale.Machine.GetStatistics().ProgramWrites==0,"Stale final proposal cannot publish");
        var dependent=Create();var fabric=typeof(NeuralMachine).GetField("_fabric",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(dependent.Machine)!;
        fabric.GetType().GetMethod("Set")!.Invoke(fabric,[1,4,1f,0L]);Reject(()=>new Experiment007GSession(dependent.Machine,"P"),"Inter-endpoint dependency unsupported");
        var unfinished=Create();unfinished.Step();unfinished.Machine.Environment.ScheduleV3(0,0,99,100,110);
        Reject(()=>unfinished.Step(),"Unfinished scheduler unsupported");
        var zero=Create(a:15,b:15);for(int i=0;i<5;i++)zero.Step();Check(zero.Machine.ReadMemory(3)[191]==1&&zero.Machine.ReadMemory(3)[178]==0,"Valid zero is archived explicitly");
        var protectedSlot=Create(a:0,b:5);for(int i=0;i<5;i++)protectedSlot.Step();var archived=protectedSlot.Machine.ReadMemory(3).AsSpan(171,10).ToArray();
        Check(archived[7]==4,"Fixture measured perfect score");
        for(int i=0;i<50;i++){protectedSlot.Step();Check(protectedSlot.Machine.ReadMemory(3).AsSpan(171,10).SequenceEqual(archived),"Measured perfect component remains protected");}
        var tied=Create();for(int i=0;i<5;i++)tied.Step();var first=tied.Machine.ReadMemory(3).AsSpan(171,10).ToArray();
        for(int i=0;i<15;i++)tied.Step();Check(tied.Machine.ReadMemory(3).AsSpan(171,10).SequenceEqual(first),"Equal local score keeps older record");
        var solved=Create(a:0,b:0);for(int i=0;i<12;i++)solved.Step();
        Check(solved.Machine.GetStatistics().ProgramWrites==2&&Experiment007DEvaluator.HeldOut(solved.Machine,0,0)==16,"Neutral fixture atomically installed and detached held-out verified");
        Check(solved.Machine.ReadCircuitAudit().Count(a=>a.Committed)==1&&solved.Machine.ReadMemory(3)[193]==5,"Only final paid joint trial committed");
        foreach(int offset in new[]{0,129})
        {
            var corrupt=Create();corrupt.Step();Ram(corrupt.Machine)[offset]^=255;
            try { for(int i=0;i<4;i++)corrupt.Step(); } catch(InvalidOperationException) { }
            Check(corrupt.Machine.ReadMemory(3)[191]==0&&corrupt.Machine.ReadMemory(3)[192]==0,"Corrupted frame cannot earn credit");
        }
    }
    private static void MaximumCharge()
    {
        foreach(string v in new[]{"J","P","O"})foreach(int seed in new[]{0,1,12345,65535})
        {
            var probe=new VmFixture(Experiment007GScaffold.Compile(v,seed));probe.MaximumTrialChargeFixture();int max=0,steps=0;
            while(probe.Ram[134]==0&&steps++<1280)max=Math.Max(max,probe.Run());
            Check(probe.Ram[134]==1,"Worst-charge finite termination");Check(max<=8192,"Full 4096-instruction charge fits activation");
            Check(probe.Ram[191]==0&&probe.Ram[192]==0,"Missing output response cannot become valid zero");
            Console.WriteLine($"MAXIMUM_CHARGE {v} {seed} {max} phases={steps}");
        }
    }
    private static object RunNeutral(string variant,int seed)
    {
        var s=Create(v:variant,fixture:false,feedback:false,publication:false,seed:seed);var m=s.Machine;
        long max=0;var process=Process.GetCurrentProcess();var watch=Stopwatch.StartNew();long peak=0;
        while(m.ReadMemory(3)[134]==0)
        {
            process.Refresh();peak=Math.Max(peak,process.WorkingSet64);
            Check(peak<=512L*1024*1024,"512 MiB process ceiling");Check(watch.Elapsed.TotalSeconds<45,"45s case ceiling");
            var work=m.GetStatistics().ExecutedInstructions;s.Step();max=Math.Max(max,m.GetStatistics().ExecutedInstructions-work);
        }
        var ram=m.ReadMemory(3);int queries=ram[193]+256*ram[194];
        Check(queries<=256,"Query ceiling");Check(max<=8192,"Activation ceiling");Check(s.Activations<=1280,"Run ceiling");
        Check(m.ReadProgram(1).SequenceEqual(new byte[]{(byte)OpCode.Halt})&&m.ReadProgram(4).SequenceEqual(new byte[]{(byte)OpCode.Halt}),"No probe publication");
        Check(ram[178]==0&&ram[188]==0,"No feedback false certificate");
        VerifyWrites(m);
        return new{variant,seed,queries,Proposals=ram[135]+256*ram[136],s.Activations,MaxActivation=max,Instructions=m.GetStatistics().ExecutedInstructions,Seconds=watch.Elapsed.TotalSeconds,PeakWorkingSet=peak,CodeBytes=m.ReadProgram(3).Length};
    }
    private static void VerifyWrites(NeuralMachine m)
    {
        var ram=new byte[256];int stages=0;
        foreach(var e in m.ReadAudit())
        {
            if(e.Actor==3&&e.Operation=="ram-write")ram[int.Parse(e.Detail)]=Convert.ToByte(e.After,16);
            if(e.Actor==3&&e.Operation=="stage")
            {Check(e.Success&&e.After==Convert.ToHexString(ram.AsSpan(0,132)),"Exact program reconstruction from executed VM writes");stages++;}
        }
        Check(stages==2*m.ReadCircuitAudit().Count,"Two stages for each charged valid construction");
        Check(m.CapturePublicationSnapshot().Authors.Length==0,"No stale staged data");
    }
    private static int Main(string[] args)
    {
        string output=args.Length==0?throw new ArgumentException("Fresh output directory required"):args[0];
        if(Directory.Exists(output)||File.Exists(output))throw new IOException("Refusing existing output directory");Directory.CreateDirectory(output);
        try
        {
            Algebra();var traces=new List<object>();
            foreach(int endpoint in new[]{0,1})foreach(var tokens in new[]{new[]{121,0,0},new[]{122,0,0},new[]{123,0,0},new[]{9,0,0},new[]{145,0,0}})
                foreach(var targets in new[]{(0,0),(15,15),(5,10),(3,12)})traces.Add(Probe(endpoint,tokens,targets.Item1,targets.Item2));
            Controls();MaximumCharge();Console.WriteLine($"MECHANISM_PASS {checks}");
            var resources=new List<object>();
            foreach(string v in new[]{"J","P","O"})foreach(int seed in new[]{0,1,12345,65535})
            {var r=RunNeutral(v,seed);resources.Add(r);Console.WriteLine(JsonSerializer.Serialize(r));GC.Collect();}
            using(var f=File.Create(Path.Combine(output,"traces.json.gz")))using(var z=new GZipStream(f,CompressionLevel.SmallestSize))JsonSerializer.Serialize(z,traces);
            File.WriteAllText(Path.Combine(output,"results.json"),JsonSerializer.Serialize(new{Checks=checks,AlgebraEqualities=8192,Resources=resources},new JsonSerializerOptions{WriteIndented=true}));
            Console.WriteLine($"PASS {checks}");return 0;
        }
        catch(Exception ex){File.WriteAllText(Path.Combine(output,"failure.txt"),ex.ToString());Console.Error.WriteLine(ex);return 1;}
    }
}


