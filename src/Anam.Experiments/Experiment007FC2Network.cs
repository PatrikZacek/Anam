using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Installs neutral endpoints, generic policy and fixed I/O topology before freeze; accepts no target labels or witness program.</summary>
public static class Experiment007FC2Network
{
    /// <summary>Creates the bounded rotadd6-v1 learner; controls independently disable aggregate score, editing or publication.</summary>
    public static NeuralMachine Create(Experiment007EPolicy policy, int seed, string condition="full", bool feedbackEnabled=true, bool editingEnabled=true, bool publicationEnabled=true, bool endpointRetention=true)
    {
        var m=new NeuralMachine(Experiment006CircuitFixture.Options with { CorrelationProtocolVersion=3,SelfModificationEnabled=editingEnabled });
        var sensor=new BytecodeAssembler().Assemble(Experiment006SynthesisScaffold.Sensor);
        foreach(var id in new[]{0,2})m.Core.InstallProgram(id,sensor,true,"007-F-C2 generic predicate input");
        foreach(var id in new[]{1,4})m.Core.InstallProgram(id,[(byte)OpCode.Halt],true,"007-F-C2 neutral endpoint; no witness");
        m.Core.InstallProgram(3,Experiment007FC2Scaffold.Compile(policy,seed,condition,publicationEnabled,endpointRetention:endpointRetention),true,"007-F-C2 v1 generic arithmetic-predicate VM joint policy");
        foreach(var source in new[]{0,2})foreach(var output in new[]{1,4})m.Core.Connect(source,output,1);
        m.Core.ConfigureOutputObservation(new(){Endpoints=[1,4],Capacity=32});
        foreach(var id in new[]{0,2,3})m.Core.ConfigureCorrelationReceiver(new(){Target=id,Sources=[255],Capacity=3,ScratchLength=id==3?0:8});
        foreach(var id in new[]{1,4})m.Core.ConfigureCorrelationReceiver(new(){Target=id,Sources=[0,2],Capacity=3});
        m.Core.ConfigureCircuitTrials(new(){ContractVersion=4,OutputEndpoints=[1,4],OutputNeuron=1,
            BehaviorVersion=condition=="no-behavior"?0:2,BehaviorAddress=200,BehaviorCapacity=4,FeedbackEnabled=feedbackEnabled,TraceIndirectWrites=true,
            MultiProgramVersion=1,MaximumStagedPrograms=2,MaximumStagedBytes=264,MaximumCandidates=256,
            MaximumInstructions=4096,MaximumAuditRecords=256});
        m.Core.Freeze();return m;
    }
}


