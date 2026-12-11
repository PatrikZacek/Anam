using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Evaluator-only truth-table labels and held-out execution. Not accepted by the policy compiler/network constructor.</summary>
public static class Experiment007DEvaluator
{
    /// <summary>Copies four public training cases into the private evaluator channel.</summary>
    public static void SetTraining(NeuralMachine machine,byte firstMask,byte secondMask)
    {
        Validate(firstMask,secondMask);
        machine.Environment.SetJointCircuitTraining((from a in new byte[]{0,128} from b in new byte[]{0,128}
            let index=(a>127?2:0)+(b>127?1:0)
            select new JointCircuitTrainingCase([new(0,a),new(2,b)],[(byte)(firstMask>>index&1),(byte)(secondMask>>index&1)])).ToArray());
    }
    /// <summary>Evaluates a detached checkpoint on sixteen non-training raw-value pairs; never wakes or changes the live learner.</summary>
    public static int HeldOut(NeuralMachine machine,byte firstMask,byte secondMask)
    {
        Validate(firstMask,secondMask);
        var fork=machine.CaptureCheckpoint().Restore();fork.ClearOutputObservations();ushort correlation=0;var correct=0;
        foreach(var a in new byte[]{1,127,129,255})foreach(var b in new byte[]{1,127,129,255})
        {
            correlation++;var tick=fork.CurrentTick;
            if(!fork.BeginOutputObservation(correlation)||!fork.Environment.ScheduleV3(0,a,correlation,tick+1,tick+8)||!fork.Environment.ScheduleV3(2,b,correlation,tick+2,tick+8))
                throw new InvalidOperationException("Held-out observation/input capacity.");
            fork.RunUntil(tick+9);var index=(a>127?2:0)+(b>127?1:0);
            if(JointOutputEvaluator.IsCorrect(fork.ReadOutputObservations(correlation),correlation,[1,4],[(byte)(firstMask>>index&1),(byte)(secondMask>>index&1)]))correct++;
        }
        return correct;
    }
    private static void Validate(byte first,byte second)
    {
        if(first>15||second>15)throw new ArgumentOutOfRangeException(nameof(first));
    }
}
