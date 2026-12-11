using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Postrun detached reconstruction only; learned bytes never return to the learner.</summary>
public static class Experiment007EInstalledAblation
{
    /// <summary>Measures necessity of each endpoint and each sensor-zero route in fresh private machines.</summary>
    public static int[] Run(NeuralMachine learned,byte first,byte second)
    {
        var results=new List<int>();
        for(var mode=0;mode<4;mode++)
        {
            var m=new NeuralMachine(Experiment006CircuitFixture.Options with{CorrelationProtocolVersion=3});
            var sensor=new BytecodeAssembler().Assemble(Experiment006SynthesisScaffold.Sensor);
            foreach(var id in new[]{0,2})m.Core.InstallProgram(id,sensor,true,"Private ablation input");
            m.Core.InstallProgram(1,mode==0?[(byte)OpCode.Halt]:learned.ReadProgram(1),true,"Detached postrun ablation");
            m.Core.InstallProgram(4,mode==1?[(byte)OpCode.Halt]:learned.ReadProgram(4),true,"Detached postrun ablation");
            foreach(var source in new[]{0,2})foreach(var output in new[]{1,4})
                if(!(source==0&&((mode==2&&output==1)||(mode==3&&output==4))))m.Core.Connect(source,output,1);
            m.Core.ConfigureOutputObservation(new(){Endpoints=[1,4],Capacity=32});
            foreach(var id in new[]{0,2})m.Core.ConfigureCorrelationReceiver(new(){Target=id,Sources=[255],Capacity=3,ScratchLength=8});
            foreach(var id in new[]{1,4})m.Core.ConfigureCorrelationReceiver(new(){Target=id,Sources=[0,2],Capacity=3});
            m.Core.Freeze();results.Add(Experiment007DEvaluator.HeldOut(m,first,second));
        }
        return results.ToArray();
    }
}
