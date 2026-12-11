using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Opt-in evaluator boundary for exact credit. Labels remain exclusively in the existing private evaluator.</summary>
public static class Experiment007GTraining
{
    /// <summary>Validates the fixed four-row binary-target contract before creating a session; never sends labels to the learner.</summary>
    public static void Set(NeuralMachine machine,IReadOnlyList<JointCircuitTrainingCase> samples)
    {
        var copy=samples.Select(x=>new JointCircuitTrainingCase(x.Inputs.ToArray(),x.ExpectedOutputs.ToArray())).ToArray();
        if(copy.Length!=4||copy.Any(x=>x.ExpectedOutputs.Length!=2||x.ExpectedOutputs.Any(y=>y>1)||x.Inputs.Length!=2)||
            !copy.SelectMany(x=>x.Inputs.Select(i=>((int)i.Target,i.Value))).SequenceEqual(
                from a in new byte[]{0,128} from b in new byte[]{0,128} from input in new[]{(0,a),(2,b)} select input))
            throw new ArgumentException("007G requires ordered {0,128} squared inputs and two binary targets.");
        machine.Environment.SetJointCircuitTraining(copy);
    }
}

