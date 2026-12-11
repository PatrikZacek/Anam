using Anam.Engine;

namespace Anam.Core;

/// <summary>
/// Experiment 003A: freezes Core, then tests a neuron-local bytecode mutation policy
/// against no-plasticity and no-feedback ablations. No LLM is referenced after initialization.
/// </summary>
public sealed class Experiment003Runner
{
    /// <summary>Evaluates one independently seeded circuit and two disabled-learning controls.</summary>
    public Experiment003Report Run(CorePlan initialPlan, string seedProvider,
        int neuronCount = 1_000, Experiment003Task? task = null)
    {
        ArgumentNullException.ThrowIfNull(initialPlan);
        ArgumentException.ThrowIfNullOrWhiteSpace(seedProvider);
        task ??= new Experiment003Task();
        if (task.MaximumEpisodes is < 3 or > 1000 || task.RequiredCorrectStreak < 1 ||
            task.RequiredCorrectStreak > task.MaximumEpisodes)
        {
            throw new ArgumentException("Invalid training budget.", nameof(task));
        }

        var options = new SimulationOptions
        {
            NeuronCount = neuronCount,
            DecayPerTick = 0f,
            SelfModificationEnabled = true
        };
        var compiled = new CorePlanCompiler().Compile(initialPlan, options);
        VerifyInitialCircuit(compiled, options, task);
        var learner = new AdaptiveStageBootstrapper().Build(
            compiled.Bytecodes[compiled.IntermediateNeuron], options.MaximumProgramBytes);

        var adaptive = RunCondition(compiled, learner, task, neuronCount, true, true, "adaptive");
        var noPlasticity = RunCondition(compiled, learner, task, neuronCount, false, true, "no-plasticity");
        var noFeedback = RunCondition(compiled, learner, task, neuronCount, true, false, "no-feedback");
        var passed = adaptive.CoreFrozen && adaptive.Converged &&
            adaptive.HeldOutPassed == task.HeldOutInputs.Count &&
            adaptive.FinalCoefficient != adaptive.InitialCoefficient &&
            adaptive.Statistics.ProgramWrites > 0 &&
            noPlasticity.HeldOutPassed < task.HeldOutInputs.Count &&
            noFeedback.HeldOutPassed < task.HeldOutInputs.Count &&
            noPlasticity.Statistics.ProgramWrites == 0 &&
            noFeedback.Statistics.ProgramWrites == 0;

        return new Experiment003Report(
            "003A - Neuron-Local Bytecode Adaptation",
            seedProvider,
            "Preauthored bounded search implemented entirely by the intermediate neuron's own ISA; NOT emergent/meta-learning",
            neuronCount,
            "x + 11 - 4 = x + 7 (certified Experiment 002 circuit)",
            "x + 5 (correctness bit only; no target parameter is passed to the neuron)",
            passed, adaptive, noPlasticity, noFeedback, initialPlan, learner.Assembly);
    }

    private static Experiment003Outcome RunCondition(CompiledCorePlan seed, AdaptiveStageProgram learner,
        Experiment003Task task, int neuronCount, bool plasticity, bool feedback, string label)
    {
        var machine = new NeuralMachine(new SimulationOptions
        {
            NeuronCount = neuronCount,
            DecayPerTick = 0f,
            SelfModificationEnabled = plasticity
        });
        foreach (var program in seed.Bytecodes)
        {
            machine.Core.InstallProgram(program.Key,
                program.Key == seed.IntermediateNeuron ? learner.Bytecode : program.Value,
                pinned: true);
        }
        foreach (var link in seed.SourcePlan.Connections)
            machine.Core.Connect(link.From, link.To, link.Strength);

        machine.Core.Freeze(); // Irreversible on this instance; learning has no Core reference.
        var initial = machine.ReadProgram(seed.IntermediateNeuron)[learner.CoefficientAddress];
        var trace = new List<Experiment003Episode>();
        var streak = 0;
        var converged = false;
        for (var episode = 0; episode < task.MaximumEpisodes; episode++)
        {
            var input = task.TrainingInputs[episode % task.TrainingInputs.Count];
            var actual = ExecuteStimulus(machine, seed.InputNeuron, seed.OutputNeuron, input);
            var expected = task.NewExpected(input);
            var correct = actual == expected;
            streak = correct ? streak + 1 : 0;
            if (feedback)
            {
                machine.Environment.DeliverFeedback(seed.IntermediateNeuron, correct);
                machine.RunUntil(machine.CurrentTick + 1);
            }
            EnsureHealthy(machine);
            var parameter = machine.ReadProgram(seed.IntermediateNeuron)[learner.CoefficientAddress];
            trace.Add(new Experiment003Episode(episode + 1, input, expected, actual, correct,
                parameter, machine.GetStatistics().ProgramWrites));
            if (streak >= task.RequiredCorrectStreak)
            {
                converged = true;
                break;
            }
        }

        // Holdout is always evaluated without feedback or program changes caused by evaluation.
        var heldOutPassed = 0;
        foreach (var input in task.HeldOutInputs)
        {
            var actual = ExecuteStimulus(machine, seed.InputNeuron, seed.OutputNeuron, input);
            if (actual == task.NewExpected(input)) heldOutPassed++;
            EnsureHealthy(machine);
        }
        return new Experiment003Outcome(label, plasticity, feedback, machine.Core.IsFrozen,
            converged, trace.Count, heldOutPassed, task.HeldOutInputs.Count,
            initial, machine.ReadProgram(seed.IntermediateNeuron)[learner.CoefficientAddress],
            machine.GetStatistics(), trace);
    }

    private static byte ExecuteStimulus(NeuralMachine machine, int inputNeuron, int outputNeuron, byte input)
    {
        machine.Environment.Stimulate(inputNeuron, input);
        machine.RunUntil(machine.CurrentTick + 3);
        return machine.ReadMemory(outputNeuron)[0];
    }

    private static void EnsureHealthy(NeuralMachine machine)
    {
        if (machine.GetStatistics().Faults != 0)
            throw new InvalidOperationException("Virtual machine fault in Experiment 003A.");
    }

    private static void VerifyInitialCircuit(CompiledCorePlan compiled, SimulationOptions options,
        Experiment003Task task)
    {
        foreach (var input in new byte[] { 5, 18, 67, 99, 1, 29 })
        {
            var machine = new NeuralMachine(options with { SelfModificationEnabled = false });
            foreach (var program in compiled.Bytecodes)
                machine.Core.InstallProgram(program.Key, program.Value);
            foreach (var link in compiled.SourcePlan.Connections)
                machine.Core.Connect(link.From, link.To, link.Strength);
            machine.Core.Stimulate(compiled.InputNeuron, input);
            machine.RunUntil(3);
            EnsureHealthy(machine);
            if (machine.ReadMemory(compiled.OutputNeuron)[0] != task.InitialExpected(input))
                throw new FormatException("Core seed does not pass the expected Experiment 002 initial circuit.");
        }
    }
}
