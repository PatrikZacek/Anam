using System.Security.Cryptography;
using System.Text.Json;
using Anam.Engine;

namespace Anam.L2L;

public sealed record FeatureState(int Regulator, int[] ExpertVotes, int[] CueVotes,
    int[] ExpertPredictions, int Cue, int Prediction, bool Pending);

public sealed record LearnerWork(long Instructions, long Deliveries, long Transmissions,
    long AuditRecords, long Clones, long Predictions, long Observations);

/// <summary>Frozen ANAM machine with cue and outcome inputs and a one-way readout.</summary>
public sealed class FeatureLearner
{
    private const int Owner = 0;
    private const int Readout = 1;
    private const int OutputAddress = 16;
    private readonly NeuralMachine machine;
    private readonly MachineStatistics baseline;
    private readonly int inheritedAudit;
    private readonly long clones;
    private long predictions;
    private long observations;

    public FeatureLearner(string mode = "adaptive", int bound = 4)
    {
        byte[] program = FeatureProgram.Get(mode, bound);
        machine = new NeuralMachine(new SimulationOptions
        {
            NeuronCount = 8, MemoryBytes = 256, MaximumProgramBytes = 4096,
            InstructionBudget = 512, MaximumPendingEvents = 32, MaximumEventsPerRun = 128,
            MaximumSynapses = 16, MaximumAuditRecords = 160_000, DiagnosticAuditProfileVersion = 2,
            SpikeProtocolV2 = true, LocalPlasticityV1 = true, AuditEnabled = true,
            GeneralizedEditingEnabled = true, SelfModificationEnabled = false,
            StructuralPlasticityEnabled = false, DecayPerTick = 0, ReinforcementPerSpike = 0
        });
        baseline = machine.GetStatistics();
        machine.Core.InstallProgram(Owner, program, true);
        machine.Core.InstallProgram(Readout, new BytecodeAssembler().Assemble($"READ R0\nSTR {OutputAddress} R0\nHALT"), true);
        machine.Core.Connect(Owner, Readout, 1);
        machine.Core.Freeze();
    }

    private FeatureLearner(NeuralMachine restored, int priorAudit)
    {
        machine = restored;
        baseline = machine.GetStatistics();
        inheritedAudit = priorAudit;
        clones = 1;
    }

    public int Regulator => Signed(machine.ReadMemory(Owner)[0]);
    public int ResidentAuditRecords => machine.ReadAudit().Count;

    public FeatureState State
    {
        get
        {
            byte[] memory = machine.ReadMemory(Owner);
            return new(Signed(memory[0]), memory[1..3].Select(Signed).ToArray(),
                memory[3..7].Select(Signed).ToArray(), [memory[7], memory[8]],
                memory[9], machine.ReadMemory(Readout)[OutputAddress], memory[10] != 0);
        }
    }

    public LearnerWork Work
    {
        get
        {
            var current = machine.GetStatistics();
            return new(current.ExecutedInstructions - baseline.ExecutedInstructions,
                current.DeliveredSpikes - baseline.DeliveredSpikes,
                current.TransmittedSpikes - baseline.TransmittedSpikes,
                ResidentAuditRecords - inheritedAudit, clones, predictions, observations);
        }
    }

    /// <summary>Byte-for-byte behavioral substrate fingerprint including all local memories and transport.</summary>
    public string Fingerprint() => Convert.ToHexString(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(machine.CaptureProtocolSnapshot())));

    /// <summary>New audit rows caused by this branch, with issuing PCs, observed payloads, and register images.</summary>
    public IEnumerable<MachineAuditEntry> Audit() => machine.ReadAudit().Skip(inheritedAudit);

    /// <summary>Laboratory task boundary. All task memory, fast traces, and inboxes are cleared in a detached sibling.</summary>
    public FeatureLearner Fork(bool retainRegulator)
    {
        if (machine.ReadMemory(Owner)[10] != 0 || machine.GetStatistics().PendingSpikes != 0)
            throw new InvalidOperationException("A task can finish only after its last observed outcome.");
        var parent = machine.CaptureProtocolSnapshot();
        var restored = machine.CreateLocalIntervention(clearState: true,
            preservedMemoryAddresses: retainRegulator ? [0] : []);
        var child = restored.CaptureProtocolSnapshot();
        if (child.Inboxes.Length != 0 || child.PendingEnvelopes.Length != 0 ||
            parent.Machine.Statistics != child.Machine.Statistics || parent.Machine.NextSequence != child.Machine.NextSequence ||
            !child.Machine.CoreFrozen || !parent.Machine.Synapses.SequenceEqual(child.Machine.Synapses) ||
            !parent.Machine.ActivatedNeuronIds.SequenceEqual(child.Machine.ActivatedNeuronIds))
            throw new InvalidOperationException("Invalid laboratory reset of scheduler or substrate.");
        foreach (var neuron in parent.Machine.Neurons)
        {
            var after = child.Machine.Neurons.Single(n => n.Id == neuron.Id);
            byte[] expected = new byte[256];
            if (neuron.Id == Owner && retainRegulator) expected[0] = machine.ReadMemory(Owner)[0];
            if (after != (neuron with { Memory = Convert.ToHexString(expected) }))
                throw new InvalidOperationException($"Unexpected state after reset in neuron {neuron.Id}.");
        }
        return new FeatureLearner(restored, ResidentAuditRecords);
    }

    /// <summary>Read an actual output before any corresponding outcome can be delivered.</summary>
    public int Predict(int cue)
    {
        if ((uint)cue >= 4) throw new ArgumentOutOfRangeException(nameof(cue));
        if (machine.ReadMemory(Owner)[10] != 0) throw new InvalidOperationException("Prediction already pending.");
        Deliver((byte)cue, true);
        predictions++;
        return machine.ReadMemory(Readout)[OutputAddress];
    }

    /// <summary>Deliver the publicly observed binary event. Only executing VM instructions update owner RAM.</summary>
    public void Observe(int outcome)
    {
        if ((uint)outcome >= 2) throw new ArgumentOutOfRangeException(nameof(outcome));
        if (machine.ReadMemory(Owner)[10] == 0) throw new InvalidOperationException("Outcome without a prediction.");
        Deliver((byte)(4 + outcome), false);
        observations++;
    }

    private void Deliver(byte payload, bool expectsOutput)
    {
        var before = machine.GetStatistics();
        long arrival = before.CurrentTick + 1;
        if (!machine.Environment.ScheduleV2(Owner, payload, checked((ushort)arrival), arrival, arrival + 1))
            throw new InvalidOperationException("Physical input rejected.");
        machine.RunUntil(arrival + 1);
        var after = machine.GetStatistics();
        if (after.Faults != 0 || after.PendingSpikes != 0 ||
            after.DeliveredSpikes - before.DeliveredSpikes != (expectsOutput ? 2 : 1) ||
            after.TransmittedSpikes - before.TransmittedSpikes != (expectsOutput ? 1 : 0))
            throw new InvalidOperationException("Unexpected VM execution or output count.");
    }

    private static int Signed(byte value) => unchecked((sbyte)value);
}
