using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text.Json;
using Anam.Engine;
using Anam.Experiments;

// Diagnostic-only access to the unmodified real interpreter. Host supplies census inputs and
// neutral fixtures, never candidate programs. All reported learner genomes come from VM RAM.
sealed class Probe
{
    static readonly Assembly Engine=typeof(NeuralMachine).Assembly;
    static readonly Type NT=Engine.GetType("Anam.Engine.Neuron")!, VT=Engine.GetType("Anam.Engine.VirtualMachine")!;
    static readonly MethodInfo Execute=VT.GetMethod("Execute")!;
    readonly object neuron=Activator.CreateInstance(NT,0,256)!, vm=Activator.CreateInstance(VT)!;
    object? hardware;
    public readonly List<byte[]> Staged=[];
    public readonly byte[] Ram;
    public Probe(byte[] code) { NT.GetMethod("ReplaceProgram")!.Invoke(neuron,[code]); Ram=(byte[])NT.GetProperty("Memory")!.GetValue(neuron)!; }
    public void MaximumTrialChargeFixture() {
        var type=Engine.GetType("Anam.Engine.LocalHardware")!;hardware=Activator.CreateInstance(type)!;
        void Set(string name,object value)=>type.GetProperty(name)!.SetValue(hardware,value);
        Set("MaximumProgramBytes",4096);Set("ReserveAudit",(Action)(()=>{}));
        Set("Audit",(Action<int,string,int,bool,string,string,string>)((a,b,c,d,e,f,g)=>{}));
        Set("CircuitBegin",(Func<int,byte,byte,byte>)((pc,a,b)=>{if(b==3)Staged.Add((byte[])NT.GetProperty("Candidate")!.GetValue(neuron)!);return 1;}));
        Set("CircuitAbort",(Action<int>)(_=>{}));
        var property=type.GetProperty("CircuitTrial")!;var outcome=Engine.GetType("Anam.Engine.CircuitTrialOutcome")!;
        var ctor=outcome.GetConstructors().Single();var pars=new[]{Expression.Parameter(typeof(int)),Expression.Parameter(typeof(int))};
        Set("CircuitTrial",Expression.Lambda(property.PropertyType,Expression.New(ctor,Expression.Constant((byte)1),Expression.Constant((byte)0),Expression.Constant(4096)),pars).Compile());
    }
    public int Run() {
        var result=Execute.Invoke(vm,[neuron,(byte)0,8192,(Action<byte>)(_=>{}),SpikeKind.Data,false,hardware,null])!;
        if((bool)result.GetType().GetProperty("Faulted")!.GetValue(result)!)throw new Exception("Real VM fault: "+result);
        return (int)result.GetType().GetProperty("Instructions")!.GetValue(result)!;
    }
}
static class Program
{
    static readonly JsonSerializerOptions Json=new(){WriteIndented=false};
    static StreamWriter Trace=null!;
    static bool FirstRecord=true;
    static readonly Probe Decoder=new(Experiment007FARandomEmitter.CompileDecoder());
    static readonly Dictionary<string,object> ValidityCache=[];
    static void Record(object row) {if(!FirstRecord)Trace.Write(',');FirstRecord=false;Trace.WriteLine(JsonSerializer.Serialize(row,Json));}
    static void Check(bool b,string message) {if(!b)throw new Exception(message);}
    static string Key(IEnumerable<int> a)=>string.Join(',',a);
    static int[] Oracle(int c,int seed,string mode) {
        if(mode=="revised")return Enumerable.Range(0,11).Select(d=>{
            int l=(c+seed+37*d)&255,r=((c>>8)+(seed>>8)+73*d)&255,k=(seed+29*d)&255;
            for(int j=0;j<6;j++){int z=(17*r+k)&255, next=(l+((z<<4)|(z>>4)))&255;l=r;r=next;k=(k+29)&255;}
            return r%149;
        }).ToArray();
        int word=mode=="old-internal-word"?c:(seed+0x7e01+0x9e37*(c&255)+((c>>8)!=0?0x3700:0))&65535;
        return Enumerable.Range(0,11).Select(d=>{int w=(word+0x7f4b*d)&65535;return (((w&255)+(w>>8))&255)%149;}).ToArray();
    }
    static Dictionary<int,int> Multiplicity(Dictionary<string,int> f)=>f.Values.GroupBy(v=>v).OrderBy(g=>g.Key).ToDictionary(g=>g.Key,g=>g.Count());
    static void Add(Dictionary<string,int> f,string key)=>f[key]=f.GetValueOrDefault(key)+1;
    static double MI(int[] counts,int n,int m) {
        var a=new double[n];var b=new double[m];double total=counts.Sum();
        for(int i=0;i<n;i++)for(int j=0;j<m;j++){a[i]+=counts[i*m+j];b[j]+=counts[i*m+j];}
        double mi=0;for(int i=0;i<n;i++)for(int j=0;j<m;j++){double v=counts[i*m+j];if(v>0)mi+=v/total*Math.Log2(v*total/(a[i]*b[j]));}return mi;
    }
    static object Census(string mode,int seed) {
        var code=Experiment007FARandomEmitter.CompileDraws(seed,mode!="revised",mode=="old-internal-word");var vm=new Probe(code);
        var marg=Enumerable.Range(0,11).Select(_=>new int[149]).ToArray();
        var cond=Enumerable.Range(0,4).Select(_=>Enumerable.Range(0,6).Select(_=>new int[149]).ToArray()).ToArray();
        var pairs=new Dictionary<string,int[]>();for(int i=0;i<6;i++)for(int j=i+1;j<6;j++)pairs[$"{i},{j}"]=new int[149*149];
        var genomes=new Dictionary<string,int>();var first=new Dictionary<string,int>();var second=new Dictionary<string,int>();
        var opPos=new int[24];var parentDonor=new int[4];var parentDonorRecombine=new int[4];
        var costs=new Dictionary<int,int>();var fixtureCounts=new long[3,4,2];
        using var digest=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for(int c=0;c<65536;c++) {
            vm.Ram[135]=(byte)c;vm.Ram[136]=(byte)(c>>8);int cost=vm.Run();costs[cost]=costs.GetValueOrDefault(cost)+1;
            var raw=vm.Ram.AsSpan(160,11).ToArray();digest.AppendData(raw);var a=raw.Select(x=>(int)x).ToArray();
            Check(a.SequenceEqual(Oracle(c,seed,mode)), $"Oracle mismatch {mode}/{seed}/{c}");
            for(int i=0;i<11;i++)marg[i][a[i]]++;
            int op=a[6]%4,p=a[8]%6,pa=a[7]%2,don=a[10]%2;cond[op][p][a[9]]++;opPos[op*6+p]++;parentDonor[pa*2+don]++;
            if(op==3)parentDonorRecombine[pa*2+don]++;
            for(int i=0;i<6;i++)for(int j=i+1;j<6;j++)pairs[$"{i},{j}"][a[i]*149+a[j]]++;
            Add(genomes,Key(a.Take(6)));Add(first,Key(a.Take(3)));Add(second,Key(a.Skip(3).Take(3)));
            for(int f=0;f<3;f++) {
                var parent=Fixture(f,pa);var donor=Fixture(f,don);var child=Construct(a,f==0?0:2,parent,donor);
                int effective=f==0?0:op;fixtureCounts[f,effective,0]++;if(child.SequenceEqual(parent))fixtureCounts[f,effective,1]++;
            }
            Record(new{Kind="census-real-vm",Mode=mode,Seed=seed,Counter=c,Draws=a,Instructions=cost});
        }
        var fixtures=new List<object>();for(int f=0;f<3;f++)for(int o=0;o<4;o++)fixtures.Add(new{Fixture=f,Operator=o,Count=fixtureCounts[f,o,0],Unchanged=fixtureCounts[f,o,1]});
        var result=new{Mode=mode,Seed=seed,Inputs=65536,CodeBytes=code.Length,OracleMismatches=0,DrawSha256=Convert.ToHexString(digest.GetHashAndReset()),
            MarginalFrequencies=marg,MarginalSupport=marg.Select(f=>f.Count(v=>v>0)).ToArray(),ConditionalReplacementFrequencies=cond,
            SubstitutionSupport=cond[1].Select(f=>f.Count(v=>v>0)).ToArray(),DistinctSix=genomes.Count,DistinctFirst=first.Count,DistinctSecond=second.Count,
            DuplicateSix=65536-genomes.Count,DuplicateRate=(65536-genomes.Count)/65536.0,
            CollisionPairs=genomes.Values.Sum(v=>(long)v*(v-1)/2),SixMultiplicity=Multiplicity(genomes),FirstMultiplicity=Multiplicity(first),SecondMultiplicity=Multiplicity(second),
            Pairwise=pairs.Select(p=>new{Slots=p.Key,Frequencies=p.Value,MutualInformationBits=MI(p.Value,149,149)}).ToArray(),
            OperatorPositionFrequencies=opPos,OperatorPositionMI=MI(opPos,4,6),ParentDonorFrequencies=parentDonor,ParentDonorMI=MI(parentDonor,2,2),
            RecombinationParentDonorFrequencies=parentDonorRecombine,SelfDonation=parentDonorRecombine[0]+parentDonorRecombine[3],
            AnalyticalFixtureNoOps=fixtures,InstructionFrequencies=costs.OrderBy(p=>p.Key).ToDictionary(p=>p.Key,p=>p.Value)};
        Console.WriteLine($"{mode} seed={seed} joint={genomes.Count}, substitution={Key(result.SubstitutionSupport)}, VM cost={costs.Keys.Min()}..{costs.Keys.Max()}");return result;
    }
    // Fixtures: empty, identical two-entry archive, maximally token-distinct two-entry archive.
    static int[] Fixture(int f,int slot)=>Enumerable.Range(0,6).Select(i=>f==2&&slot==1?143+i:i).ToArray();
    static int[] Construct(int[] a,int occupancy,int[] parent,int[] donor) {
        int op=a[6]%4,p=a[8]%6;if(occupancy==0||op==0)return a.Take(6).ToArray();
        var child=(int[])parent.Clone();if(op==1)child[p]=a[9];if(op==2)(child[p],child[p/3*3])=(child[p/3*3],child[p]);if(op==3)child[p]=donor[p];return child;
    }
    static void Initialize(byte[] ram,int fixture) {
        ram[132]=1;ram[156]=(byte)(fixture==0?0:2);
        for(int s=0;s<2;s++)for(int i=0;i<6;i++)ram[(s==0?171:188)+i]=(byte)Fixture(fixture,s)[i];
    }
    static byte[][] Decode(int[] genome) {
        for(int i=0;i<6;i++)Decoder.Ram[138+i]=(byte)genome[i];var result=new byte[2][];
        for(int e=0;e<2;e++) {Decoder.Ram[146]=(byte)(138+3*e);Decoder.Run();result[e]=Decoder.Ram.Take(132).ToArray();
            Check(result[e].SequenceEqual(Experiment006DGrammar.Program(genome.Skip(e*3).Take(3).ToArray())),"Independent VM decoder equality");}
        return result;
    }
    static object LabelFreeValidity(int[] genome,byte[][] programs) {
        string key=Key(genome);if(ValidityCache.TryGetValue(key,out var cached))return cached;
        bool valid=true;long cost=0;var observations=new List<OutputObservation[]>();
        foreach(byte a in new byte[]{0,128})foreach(byte b in new byte[]{0,128}) {
            var m=new NeuralMachine(Experiment006CircuitFixture.Options with{CorrelationProtocolVersion=3,InstructionBudget=512,AuditEnabled=false});
            var sensor=new BytecodeAssembler().Assemble(Experiment006SynthesisScaffold.Sensor);
            foreach(int id in new[]{0,2}) {m.Core.InstallProgram(id,sensor,true,"label-free validity sensor");m.Core.ConfigureCorrelationReceiver(new(){Target=id,Sources=[255],Capacity=3,ScratchLength=8});}
            for(int e=0;e<2;e++){int id=e==0?1:4;m.Core.InstallProgram(id,programs[e],true,"detached execution of VM-decoded candidate; never a learner input");m.Core.ConfigureCorrelationReceiver(new(){Target=id,Sources=[0,2],Capacity=3});}
            foreach(int source in new[]{0,2})foreach(int target in new[]{1,4})m.Core.Connect(source,target,1);
            m.Core.ConfigureOutputObservation(new(){Endpoints=[1,4],Capacity=32});m.Core.Freeze();
            Check(m.BeginOutputObservation(1)&&m.Environment.ScheduleV3(0,a,1,1,8)&&m.Environment.ScheduleV3(2,b,1,2,8),"Label-free stimulus accepted");m.RunUntil(9);
            var rows=m.ReadOutputObservations(1).ToArray();observations.Add(rows);cost+=m.GetStatistics().ExecutedInstructions;
            valid &= m.GetStatistics().Faults==0&&rows.Length==2&&rows.All(o=>o.Ready&&o.Completed&&o.ExecutionValid);
        }
        var result=new{Valid=valid,Instructions=cost,Observations=observations,ExpectedLabelsSupplied=false,PerActivationCap=512,Scope="detached label-free execution; no correctness or fitness score"};ValidityCache[key]=result;return result;
    }
    static object Matched(string mode,int seed,int fixture,Experiment007EPolicy? retention=null) {
        var code=Experiment007FAScaffold.Compile(retention??Experiment007EPolicy.Recency,seed,publicationEnabled:false,generationOnly:true,originalGenerator:mode=="old-episode");
        var left=new Probe(code);var replay=new Probe(code);Initialize(left.Ram,fixture);Initialize(replay.Ram,fixture);
        Probe? keeper=retention.HasValue?new Probe(Experiment007FARandomEmitter.CompileRetention(retention.Value)):null;
        var structures=new HashSet<string>();var costs=new Dictionary<int,int>();int duplicates=0,unchangedRecombination=0,recombinations=0,valid=0;long retentionInstructions=0;
        for(int attempt=1;attempt<=256;attempt++) {
            var before=(byte[])left.Ram.Clone();int cost=left.Run(),cost2=replay.Run();Check(cost==cost2&&left.Ram.SequenceEqual(replay.Ram),"Exact matched replay");
            costs[cost]=costs.GetValueOrDefault(cost)+1;
            var ram=left.Ram;var a=Oracle(attempt,seed,mode);
            int[] domains=mode=="old-episode"?Enumerable.Range(0,11).ToArray():before[156]==0||a[6]%4==0?[6,0,1,2,3,4,5]:a[6]%4==1?[6,7,8,9]:a[6]%4==2?[6,7,8]:[6,7,8,10];
            foreach(int domain in domains)Check(ram[160+domain]==a[domain],"Matched draws oracle");
            var genome=ram.AsSpan(138,6).ToArray().Select(b=>(int)b).ToArray();
            int pa=ram[153],don=ram[154],op=ram[152],pos=ram[155];
            var parent=before.AsSpan(pa==0?171:188,6).ToArray().Select(b=>(int)b).ToArray();var donor=before.AsSpan(don==0?171:188,6).ToArray().Select(b=>(int)b).ToArray();
            Check(genome.SequenceEqual(Construct(a,before[156],parent,donor)),"VM construction provenance");
            bool duplicate=!structures.Add(Key(genome));if(duplicate)duplicates++;
            bool unchanged=genome.SequenceEqual(parent);if(op==3){recombinations++;if(unchanged)unchangedRecombination++;}
            var programs=Decode(genome);var executionValidity=LabelFreeValidity(genome,programs);
            foreach(var program in programs)new BytecodeVerifier().Verify(program);valid++;
            Record(new{Kind="matched-real-vm",Mode=mode,Seed=seed,Fixture=fixture,Retention=retention?.ToString(),Attempt=attempt,Counter=attempt,DomainIds=domains,Draws=domains.Select(d=>(int)ram[160+d]).ToArray(),
                Genome=genome,CanonicalProgramHex=programs.Select(Convert.ToHexString).ToArray(),Operator=op,Position=op==0?(int?)null:pos,Parent=op==0?(int?)null:pa,Donor=op==3?(int?)don:null,
                ParentBirthAttempt=op==0?(int?)null:pa==0?before[186]+256*before[187]:before[247]+256*before[248],
                DonorBirthAttempt=op!=3?(int?)null:don==0?before[186]+256*before[187]:before[247]+256*before[248],
                ParentGenome=parent,DonorGenome=donor,Duplicate=duplicate,Unchanged=unchanged,SyntacticValidity=true,ExecutionValidity=executionValidity,Instructions=cost,Replay=true});
            if(keeper!=null) {
                Array.Copy(ram,keeper.Ram,256);keeper.Ram[144]=0;
                for(int i=0;i<8;i++){keeper.Ram[207+5*i]=0;keeper.Ram[208+5*i]=7;}
                retentionInstructions+=keeper.Run();Check(keeper.Ram[156]<=2,"Retention bounded occupancy");
                Array.Copy(keeper.Ram,left.Ram,256);Array.Copy(keeper.Ram,replay.Ram,256);
            }
        }
        return new{Mode=mode,Seed=seed,Fixture=fixture,Retention=retention?.ToString(),Attempts=256,CodeBytes=code.Length,DistinctStructures=structures.Count,Duplicates=duplicates,Recombinations=recombinations,
            UnchangedRecombination=unchangedRecombination,SyntacticallyValid=valid,ExactReplay=true,Provenance=true,InstructionFrequencies=costs,RetentionInstructions=retentionInstructions};
    }
    static object Integrated(Experiment007EPolicy policy,int seed,bool original) {
        var code=Experiment007FAScaffold.Compile(policy,seed,publicationEnabled:false,originalGenerator:original);
        var vm=new Probe(code);Initialize(vm.Ram,2);vm.Ram[132]=0;vm.MaximumTrialChargeFixture();
        var costs=new Dictionary<int,int>();
        for(int attempt=1;attempt<=256;attempt++) {
            for(int i=0;i<8;i++){vm.Ram[207+5*i]=(byte)(attempt+i);vm.Ram[208+5*i]=7;}
            vm.Staged.Clear();int cost=vm.Run();costs[cost]=costs.GetValueOrDefault(cost)+1;
            Check(vm.Staged.Count==2,"Two VM-decoded endpoints staged");
            for(int e=0;e<2;e++)Check(vm.Staged[e].SequenceEqual(Experiment006DGrammar.Program(vm.Ram.AsSpan(138+3*e,3).ToArray().Select(b=>(int)b).ToArray())),"Independent decoder oracle");
            Record(new{Kind="integrated-resource-fixture",Policy=policy.ToString(),Seed=seed,Original=original,Attempt=attempt,ChargedInstructions=cost,ActualInterpreterInstructions=cost-4096,SyntheticTrialCharge=4096,Genome=Convert.ToHexString(vm.Ram.AsSpan(138,6)),DecoderOracle=true});
        }
        return new{Policy=policy.ToString(),Seed=seed,Original=original,Attempts=256,ProgramBytes=code.Length,InstructionFrequencies=costs,SyntheticMaximumTrialCharge=4096,DecoderOracle=true,TargetLabels=false};
    }
    static object NetworkCheck(Experiment007EPolicy policy) {
        var m=Experiment007FANetwork.Create(policy,12345,feedbackEnabled:false,publicationEnabled:false);
        var costs=new Dictionary<long,int>();
        for(int i=1;i<=256;i++) {
            long before=m.GetStatistics().ExecutedInstructions;Experiment007DRunner.Run(m,1);long cost=m.GetStatistics().ExecutedInstructions-before;
            costs[cost]=costs.GetValueOrDefault(cost)+1;
            var ram=m.ReadMemory(3);Check((ram[135]+256*ram[136])==i,"Network attempt budget");
            var pair=m.ReadCircuitAudit().Last().Programs!;
            for(int e=0;e<2;e++)Check(pair[e].CodeHex==Convert.ToHexString(Experiment006DGrammar.Program(ram.AsSpan(138+3*e,3).ToArray().Select(b=>(int)b).ToArray())),"Actual staging decoder oracle");
            Record(new{Kind="label-free-network",Policy=policy.ToString(),Seed=12345,Attempt=i,Genome=Convert.ToHexString(ram.AsSpan(138,6)),Instructions=cost,Status=m.ReadCircuitAudit().Last().EvaluationStatus});
        }
        Check(m.GetStatistics().Faults==0,"Label-free full-network faults");
        return new{Policy=policy.ToString(),Attempts=256,Faults=0,ExpectedLabelsSupplied=false,InstructionFrequencies=costs,TrialStatus="No public training cases; intentional label-free rejection",DecoderOracle=true};
    }
    public static int Main(string[] args) {
        string output=args[0];Directory.CreateDirectory(output);var sw=Stopwatch.StartNew();var process=Process.GetCurrentProcess();var cpu=process.TotalProcessorTime;
        using(var file=new FileStream(Path.Combine(output,"Experiment-007-F-A-traces.json.gz"),FileMode.CreateNew))
        using(var gz=new GZipStream(file,CompressionLevel.SmallestSize))
        using(Trace=new StreamWriter(gz)) {
            Trace.Write("{\"Records\":[");
            var census=new List<object>();foreach(var mode in new[]{"old-internal-word","old-episode","revised"})census.Add(Census(mode,0));
            foreach(int seed in new[]{1,12345,65535})census.Add(Census("revised",seed));
            for(int token=0;token<149;token++)Decode(Enumerable.Repeat(token,6).ToArray());
            File.WriteAllText(Path.Combine(output,"Experiment-007-F-A-coverage.json"),JsonSerializer.Serialize(new{Version="007FA-rotadd6-v1",Census=census},Json));
            var controls=new List<object>();foreach(int seed in new[]{0,1,12345,65535})foreach(int fixture in new[]{0,1,2})foreach(string mode in new[]{"old-episode","revised"})controls.Add(Matched(mode,seed,fixture));
            foreach(var policy in new[]{Experiment007EPolicy.Recency,Experiment007EPolicy.Fitness,Experiment007EPolicy.Behavior})foreach(string mode in new[]{"old-episode","revised"})controls.Add(Matched(mode,12345,2,policy));
            var integrated=new List<object>();foreach(int seed in new[]{0,1,12345,65535})foreach(var policy in new[]{Experiment007EPolicy.Recency,Experiment007EPolicy.Fitness,Experiment007EPolicy.Behavior})foreach(bool original in new[]{true,false})integrated.Add(Integrated(policy,seed,original));
            var networks=new[]{Experiment007EPolicy.Recency,Experiment007EPolicy.Fitness,Experiment007EPolicy.Behavior}.Select(NetworkCheck).ToArray();
            var full=new List<object>();foreach(var policy in new[]{Experiment007EPolicy.Recency,Experiment007EPolicy.Fitness,Experiment007EPolicy.Behavior}) {
                var code=Experiment007FAScaffold.Compile(policy,12345);full.Add(new{Policy=policy.ToString(),ProgramBytes=code.Length,Cap=4096});
            }
            process.Refresh();
            File.WriteAllText(Path.Combine(output,"Experiment-007-F-A-results.json"),JsonSerializer.Serialize(new{Decision="GENERATOR_COVERAGE_PARTIAL",Reason="Pending historical regressions",Controls=controls,Integrated=integrated,Networks=networks,FullPolicy=full,
                Resources=new{WallSeconds=sw.Elapsed.TotalSeconds,CpuSeconds=(process.TotalProcessorTime-cpu).TotalSeconds,PeakWorkingSetBytes=process.PeakWorkingSet64,ProcessorCount=Environment.ProcessorCount,CPUOnly=true,InstructionCap=8192,NeuronRAM=256},
                ScientificExperimentsExecuted=false,TraceFormat="gzip UTF-8 JSON object with Records array; census-real-vm rows are diagnostic draws, matched-real-vm rows are VM-constructed candidates"},Json));
            Trace.Write("]}");
        }
        return 0;
    }
}
