using Anam.Engine;
namespace Anam.Experiments;
/// <summary>Eight-neuron fixed interface fixture. No online host learner.</summary>
public static class Experiment008ANetwork
{
    /// <summary>Creates a frozen machine with bounded, opt-in local-only capabilities.</summary>
    public static NeuralMachine Create(string control = "SSC", bool dataReference = false, int[]? ids = null)
    {
        ids ??= Enumerable.Range(0,8).ToArray();
        var m = Bare();
        foreach (var role in new[] {0,1,2}) m.Core.InstallProgram(ids[role],Experiment008APrograms.Relay(),true);
        m.Core.InstallProgram(ids[5],Experiment008APrograms.Readout(),true);
        foreach (var role in new[] {3,4}) {
            m.Core.InstallProgram(ids[role],Experiment008APrograms.Sequence((byte)ids[2],(byte)ids[5],dataReference),true);
            m.Core.ConfigureLocalPlasticity(new() { Owner=ids[role], MutableBytes=dataReference ? [] : [2], OutgoingTargets=[ids[5]], CodeEnabled=control.Contains('C'), SynapsesEnabled=control is "SS" or "SSC" });
        }
        foreach (var edge in new[] {(0,3),(1,4),(2,3),(2,4),(3,5),(4,5)}) m.Core.Connect(ids[edge.Item1],ids[edge.Item2],1);
        m.Core.Freeze(); return m;
    }
    /// <summary>Hardware budgets are fixed before validation.</summary>
    public static NeuralMachine Bare() => new(new() { NeuronCount=8, MemoryBytes=256, MaximumProgramBytes=4096,
        InstructionBudget=8192, MaximumPendingEvents=32, MaximumEventsPerRun=128, MaximumAuditRecords=100000,
        MaximumSynapses=16, SpikeProtocolV2=true, LocalPlasticityV1=true, AuditEnabled=true,
        GeneralizedEditingEnabled=true, SelfModificationEnabled=true, StructuralPlasticityEnabled=true,
        DecayPerTick=0, ReinforcementPerSpike=0 });
    /// <summary>Runs a predetermined schedule; fresh monotonically increasing epoch per time slot.</summary>
    public static void Expose(NeuralMachine m, string history, int cycles = 8, int[]? ids = null)
    {
        ids ??= Enumerable.Range(0,8).ToArray(); long start=m.CurrentTick;
        for (int t=1;t<=cycles*32;t++) {
            long tick=start+t; var phase=(t-1)%32+1;
            if (phase==1) Input(m,ids[0],3,tick);
            if (phase==17) Input(m,ids[1],3,tick);
            if (phase==(history=="paired" ? 5 : history=="reversed" ? 21 : 13)) Input(m,ids[2],1,tick);
            if (t%4==0) { Input(m,ids[3],0,tick); Input(m,ids[4],0,tick); }
            m.RunUntil(tick);
        }
        m.RunUntil(start+cycles*32);
    }
    /// <summary>Schedules one observed event; no expected answer or phase is delivered.</summary>
    public static void Input(NeuralMachine m, int target, byte value, long tick)
    {
        if (!m.Environment.ScheduleV2(target,value,checked((ushort)tick),tick,tick+3)) throw new InvalidOperationException("Input rejected.");
    }
    /// <summary>Diagnostic cue-only response on an isolated clone with complete fast/trace reset.</summary>
    public static int Probe(NeuralMachine live, int cue, int readout=5)
    {
        var m=live.CreateLocalIntervention(clearState:true); var tick=m.CurrentTick+1;
        Input(m,cue,3,tick); m.RunUntil(tick+3); return m.ReadMemory(readout)[1];
    }
}

