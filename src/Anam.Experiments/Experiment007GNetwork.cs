using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Eight-neuron opt-in 007G hardware; no glial cells or host candidate selection.</summary>
public static class Experiment007GNetwork
{
    /// <summary>Constructs a fresh network with frozen neutral endpoints and the requested label-blind policy.</summary>
    public static NeuralMachine Create(string variant,int seed,bool fixture=false,bool feedback=true,bool editing=true,bool publication=true)
    {
        var m=new NeuralMachine(Experiment006CircuitFixture.Options with {CorrelationProtocolVersion=3,SelfModificationEnabled=editing});
        var sensor=new BytecodeAssembler().Assemble(Experiment006SynthesisScaffold.Sensor);
        foreach(int id in new[]{0,2})m.Core.InstallProgram(id,sensor,true,"007G neutral sensory predicate");
        foreach(int id in new[]{1,4})m.Core.InstallProgram(id,[(byte)OpCode.Halt],true,"007G inert initial endpoint");
        m.Core.InstallProgram(3,Experiment007GScaffold.Compile(variant,seed,fixture,publication),true,"007G VM endpoint search and active credit");
        foreach(int source in new[]{0,2})foreach(int output in new[]{1,4})m.Core.Connect(source,output,1);
        m.Core.ConfigureOutputObservation(new(){Endpoints=[1,4],Capacity=32});
        foreach(int id in new[]{0,2,3})m.Core.ConfigureCorrelationReceiver(new(){Target=id,Sources=[255],Capacity=3,ScratchLength=id==3?0:8});
        foreach(int id in new[]{1,4})m.Core.ConfigureCorrelationReceiver(new(){Target=id,Sources=[0,2],Capacity=3});
        m.Core.ConfigureCircuitTrials(new(){ContractVersion=4,DirectLocalScoreVersion=variant=="O"?1:0,OutputEndpoints=[1,4],OutputNeuron=1,BehaviorVersion=2,BehaviorAddress=200,
            BehaviorCapacity=4,FeedbackEnabled=feedback,TraceIndirectWrites=true,MultiProgramVersion=1,MaximumStagedPrograms=2,
            MaximumStagedBytes=264,MaximumCandidates=256,MaximumInstructions=4096,MaximumAuditRecords=256});
        m.Core.Freeze();return m;
    }
}
