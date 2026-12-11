using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Bounded wake-up scheduler. It never constructs candidates, selects programs, computes reward or edits a frozen machine.</summary>
public static class Experiment007DRunner
{
    /// <summary>Reads only the VM-owned progress region.</summary>
    public static Experiment007DLearnerState ReadState(NeuralMachine machine)
    {
        var ram=machine.ReadMemory(3);
        return new(ram[132]!=0,ram[134]!=0,ram[135]|ram[136]<<8,ram[137],ram[141],ram[142]);
    }
    /// <summary>Delivers at most one generation wake-up per activation, stopping only on the VM's done flag or the caller's hard budget.</summary>
    public static Experiment007DLearnerState Run(NeuralMachine machine,int maximumActivations=256,CancellationToken cancellationToken=default)
    {
        if(maximumActivations is < 0 or > 256)throw new ArgumentOutOfRangeException(nameof(maximumActivations));
        for(var activation=0;activation<maximumActivations && !ReadState(machine).Done;activation++)
        {
            cancellationToken.ThrowIfCancellationRequested();var tick=machine.CurrentTick;
            if(tick>ushort.MaxValue-3 || !machine.Environment.ScheduleV3(3,0,(ushort)(tick+1),tick+1,tick+2))
                throw new InvalidOperationException("Learner wake-up rejected or correlation exhausted.");
            machine.RunUntil(tick+3,cancellationToken);
            if(machine.GetStatistics().Faults!=0)throw new InvalidOperationException("Learner VM fault; no hidden host retry.");
        }
        return ReadState(machine);
    }
}
