using System.Text.Json;
using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Public invalid/valid proposal gate. Does not claim autonomous algorithm synthesis.</summary>
public sealed class Experiment006BRunner
{
    /// <summary>Executes both proposals entirely through the neuron instruction protocol after Core freeze.</summary>
    public IReadOnlyList<Experiment006BCase> Run(CancellationToken token = default)
    {
        var results = new List<Experiment006BCase>();
        var validCode = new BytecodeAssembler().Assemble(Experiment006Fixture.Receiver);
        foreach (var valid in new[] { false, true })
        {
            token.ThrowIfCancellationRequested();
            var code = valid ? validCode : new byte[] { (byte)OpCode.Jump, 1, 0 };
            var machine = Experiment006CircuitFixture.Create(Experiment006CircuitFixture.Author(code));
            machine.Core.Freeze(); machine.Environment.SetCircuitTraining(Experiment006CircuitFixture.Training());
            var initial = machine.CaptureProtocolSnapshot();
            var before = JsonSerializer.Serialize(machine.CaptureCircuitState(0, 1, 2));
            Experiment006CircuitFixture.Activate(machine, 0, 1, token: token);
            var unchanged = before == JsonSerializer.Serialize(machine.CaptureCircuitState(0, 1, 2));
            Experiment006CircuitFixture.Activate(machine, 1, 2, token: token);
            var attempt = machine.ReadCircuitAudit().Single();
            var passed = unchanged && attempt.Committed == valid && attempt.ExecutionValid == valid &&
                (!valid || attempt.TrainingScore == 4 && machine.ReadProgram(1).SequenceEqual(validCode) &&
                    machine.GetStatistics().ActiveSynapses == 2 && machine.ReadMemory(1).All(b => b == 0));
            results.Add(new(valid ? "valid-atomic-install" : "invalid-branch-rejection", passed, attempt.ExecutionValid,
                attempt.Committed, unchanged, initial, machine.CaptureProtocolSnapshot(), machine.ReadCircuitAudit().ToArray(), machine.ReadAudit().ToArray()));
        }
        return results;
    }
}
