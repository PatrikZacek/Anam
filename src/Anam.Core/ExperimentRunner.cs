using Anam.Engine;

namespace Anam.Core;

/// <summary>Repeatedly asks Core to propose a network and evaluates it without teaching to the holdout.</summary>
public sealed class ExperimentRunner
{
    private const string SinkAssembly = "READ R0\nSTR 0 R0\nHALT";
    private readonly ICoreProgrammer _programmer;
    private readonly CorePlanCompiler _compiler = new();
    private readonly byte[] _probeSink = new BytecodeAssembler().Assemble(SinkAssembly);

    /// <summary>Creates an experiment runner using the selected program generator.</summary>
    public ExperimentRunner(ICoreProgrammer programmer)
    {
        _programmer = programmer ?? throw new ArgumentNullException(nameof(programmer));
    }

    /// <summary>Runs compilation and training probes, then evaluates held-out inputs once.</summary>
    public async Task<ExperimentReport> RunAsync(
        ExperimentTask task,
        int neuronCount = 1_000,
        int maximumAttempts = 3,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(task);
        if (neuronCount < 3 || maximumAttempts < 1 || maximumAttempts > 20)
        {
            throw new ArgumentOutOfRangeException(nameof(neuronCount), "Three neurons minimum; attempts between 1 and 20.");
        }

        var options = new SimulationOptions { NeuronCount = neuronCount, DecayPerTick = 0f };
        var attempts = new List<ExperimentAttempt>();
        string? feedback = null;
        for (var attempt = 1; attempt <= maximumAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CorePlan? plan = null;
            try
            {
                var request = new CoreRequest(task.Description, neuronCount,
                    options.MaximumProgramBytes, options.MemoryBytes, feedback, attempt);
                plan = await _programmer.ProposeAsync(request, cancellationToken);
                var compiled = _compiler.Compile(plan, options);
                foreach (var input in task.TrainingInputs)
                {
                    AssertStage(compiled.Bytecodes[compiled.InputNeuron], input, task.AfterFirst(input), "Stage A");
                    var intermediateInput = task.AfterFirst(input);
                    AssertStage(compiled.Bytecodes[compiled.IntermediateNeuron], intermediateInput,
                        task.AfterSecond(intermediateInput), "Stage B");
                    var actual = RunCircuit(compiled, options, input);
                    var expected = task.Expected(input);
                    if (actual != expected)
                    {
                        throw new InvalidOperationException(
                            $"Training input {input}: expected final RAM[0]={expected}, observed {actual}.");
                    }
                }

                attempts.Add(new ExperimentAttempt(attempt, _programmer.Name, true,
                    "Training tests passed (stage-level and end-to-end).", plan));
                var heldoutPassed = 0;
                foreach (var input in task.HeldOutInputs)
                {
                    try
                    {
                        AssertStage(compiled.Bytecodes[compiled.InputNeuron], input, task.AfterFirst(input), "Stage A");
                        var intermediateInput = task.AfterFirst(input);
                        AssertStage(compiled.Bytecodes[compiled.IntermediateNeuron], intermediateInput,
                            task.AfterSecond(intermediateInput), "Stage B");
                        if (RunCircuit(compiled, options, input) == task.Expected(input)) heldoutPassed++;
                    }
                    catch (InvalidOperationException)
                    {
                        // Held-out failures are recorded, never fed into a new Core prompt.
                    }
                }

                return new ExperimentReport("002 - Core Programming", _programmer.Name, neuronCount,
                    true, heldoutPassed == task.HeldOutInputs.Count, heldoutPassed,
                    task.HeldOutInputs.Count, attempts, plan);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                feedback = ex.Message;
                attempts.Add(new ExperimentAttempt(attempt, _programmer.Name, false, feedback, plan));
            }
        }

        return new ExperimentReport("002 - Core Programming", _programmer.Name, neuronCount,
            false, false, 0, task.HeldOutInputs.Count, attempts, null);
    }

    private void AssertStage(byte[] bytecode, byte input, byte expected, string label)
    {
        var options = new SimulationOptions { NeuronCount = 2, DecayPerTick = 0f };
        var machine = new NeuralMachine(options);
        machine.Core.InstallProgram(0, bytecode);
        machine.Core.InstallProgram(1, _probeSink);
        machine.Core.Connect(0, 1, 1f);
        machine.Core.Stimulate(0, input);
        machine.RunUntil(2);
        var result = machine.ReadMemory(1)[0];
        if (machine.GetStatistics().Faults != 0 || result != expected)
        {
            throw new InvalidOperationException(
                $"{label} failed for input {input}: expected {expected}, observed {result} (faults={machine.GetStatistics().Faults}).");
        }
    }

    private static byte RunCircuit(CompiledCorePlan compiled, SimulationOptions options, byte input)
    {
        var machine = new NeuralMachine(options);
        foreach (var program in compiled.Bytecodes)
        {
            machine.Core.InstallProgram(program.Key, program.Value);
        }

        foreach (var link in compiled.SourcePlan.Connections)
        {
            machine.Core.Connect(link.From, link.To, link.Strength);
        }

        machine.Core.Stimulate(compiled.InputNeuron, input);
        machine.RunUntil(3);
        if (machine.GetStatistics().Faults != 0)
        {
            throw new InvalidOperationException($"VM faulted {machine.GetStatistics().Faults} time(s).");
        }

        return machine.ReadMemory(compiled.OutputNeuron)[0];
    }
}
