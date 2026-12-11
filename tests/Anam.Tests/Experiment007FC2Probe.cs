using System.Reflection;
using System.Linq.Expressions;
using Anam.Engine;
namespace Anam.Tests;
internal sealed class Experiment007FC2Probe
{
    static readonly Assembly Engine=typeof(NeuralMachine).Assembly;
    static readonly Type NT=Engine.GetType("Anam.Engine.Neuron")!, VT=Engine.GetType("Anam.Engine.VirtualMachine")!;
    static readonly MethodInfo Execute=VT.GetMethod("Execute")!;
    readonly object neuron=Activator.CreateInstance(NT,0,256)!, vm=Activator.CreateInstance(VT)!;
    object? hardware;
    public readonly List<byte[]> Staged=[];
    public readonly byte[] Ram;
    public Experiment007FC2Probe(byte[] code) { NT.GetMethod("ReplaceProgram")!.Invoke(neuron,[code]); Ram=(byte[])NT.GetProperty("Memory")!.GetValue(neuron)!; }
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
    public int Run(byte advice=0) {
        var result=Execute.Invoke(vm,[neuron,advice,8192,(Action<byte>)(_=>{}),SpikeKind.Data,false,hardware,null])!;
        if((bool)result.GetType().GetProperty("Faulted")!.GetValue(result)!)throw new Exception("Real VM fault: "+result);
        return (int)result.GetType().GetProperty("Instructions")!.GetValue(result)!;
    }
}
