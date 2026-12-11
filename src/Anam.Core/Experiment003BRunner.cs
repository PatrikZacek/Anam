using Anam.Engine;

namespace Anam.Core;

/// <summary>
/// Experiment 003B: an external Core synthesizes a learner once; isolated frozen
/// virtual neurons then learn several unknown coefficient targets using 1-bit feedback.
/// </summary>
public sealed class Experiment003BRunner
{
    private static readonly byte[] Sink = new BytecodeAssembler().Assemble("READ R0\nSTR 0 R0\nHALT");
    private readonly LearningPolicyCompiler _policyCompiler = new();

    /// <summary>
    /// Runs model proposals through visible development tests. Once one passes, evaluates
    /// sealed scenarios exactly once, without allowing further model calls or retries.
    /// </summary>
    public async Task<Experiment003BReport> RunAsync(
        CorePlan initialPlan,
        string seedProvider,
        ILearningPolicyProgrammer policyProgrammer,
        int neuronCount = 1_000,
        int maximumAttempts = 3,
        Experiment003BTask? task = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(initialPlan);
        ArgumentNullException.ThrowIfNull(policyProgrammer);
        ArgumentException.ThrowIfNullOrWhiteSpace(seedProvider);
        task ??= new Experiment003BTask();
        if (maximumAttempts is < 1 or > 20 || task.MaximumEpisodes is < 3 or > 256 ||
            task.RequiredCorrectStreak < 1 || task.RequiredCorrectStreak > task.MaximumEpisodes ||
            task.DevelopmentCoefficients.Count == 0 || task.SealedCoefficients.Count == 0 ||
            task.DevelopmentCoefficients.Any(x => x > Experiment003BTask.MaximumCoefficient) ||
            task.SealedCoefficients.Any(x => x > Experiment003BTask.MaximumCoefficient) ||
            task.DevelopmentCoefficients.Intersect(task.SealedCoefficients).Any())
        {
            throw new ArgumentException("Invalid benchmark configuration.", nameof(task));
        }

        var options = new SimulationOptions
        {
            NeuronCount = neuronCount,
            DecayPerTick = 0f,
            SelfModificationEnabled = true,
            MaximumEventsPerRun = 2048
        };
        var seed = new CorePlanCompiler().Compile(initialPlan, options);
        VerifySeed(seed, options);

        var attempts = new List<LearningPolicyAttempt>();
        var development = new List<Experiment003BCase>();
        var sealedResults = new List<Experiment003BCase>();
        var noPlasticity = new List<Experiment003BCase>();
        var noFeedback = new List<Experiment003BCase>();
        string? accepted = null;
        string? feedback = null;

        for (var attemptNumber = 1; attemptNumber <= maximumAttempts; attemptNumber++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            LearningPolicyProposal? proposal = null;
            try
            {
                proposal = await policyProgrammer.ProposeAsync(new LearningPolicyRequest(
                    attemptNumber, options.MaximumProgramBytes, options.InstructionBudget,
                    task.MaximumEpisodes, feedback), cancellationToken);
                var policy = _policyCompiler.Compile(proposal.Assembly, options.MaximumProgramBytes);
                VerifyInitialPolicy(policy, options);

                var candidateDevelopment = task.DevelopmentCoefficients.Select(target =>
                    RunCase(seed, policy, task, neuronCount, target,
                        "development", plasticity: true, feedbackEnabled: true)).ToList();
                development = candidateDevelopment;
                var failed = candidateDevelopment.Where(result => !Passes(result)).ToArray();
                if (failed.Length != 0)
                {
                    feedback = string.Join(" | ", failed.Select(result =>
                        $"development target {result.TargetCoefficient}: " +
                        $"converged={result.Converged}, correct={result.HoldoutPassed}/{result.HoldoutTotal}, " +
                        $"final CONST={result.FinalCoefficient}, writes={result.ProgramWrites}, " +
                        $"faults={result.MachineFaults}"));
                    attempts.Add(new LearningPolicyAttempt(attemptNumber, false, feedback, proposal.Assembly));
                    continue;
                }

                accepted = proposal.Assembly;
                attempts.Add(new LearningPolicyAttempt(attemptNumber, true,
                    "Development targets converged. Core is now sealed from all evaluation results.", accepted));

                // No Core/LLM reference is passed into any of the following VM runs.
                // Each scenario starts from the same frozen circuit and independently reset RAM.
                sealedResults = task.SealedCoefficients.Select(target =>
                    RunCase(seed, policy, task, neuronCount, target,
                        "sealed", plasticity: true, feedbackEnabled: true)).ToList();
                noPlasticity = task.SealedCoefficients.Select(target =>
                    RunCase(seed, policy, task, neuronCount, target,
                        "no-plasticity", plasticity: false, feedbackEnabled: true)).ToList();
                noFeedback = task.SealedCoefficients.Select(target =>
                    RunCase(seed, policy, task, neuronCount, target,
                        "no-feedback", plasticity: true, feedbackEnabled: false)).ToList();
                break;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Includes invalid model JSON/ISA and development execution failures.
                // Sealed evaluations never cause another model request.
                feedback = ex.Message;
                attempts.Add(new LearningPolicyAttempt(attemptNumber, false,
                    $"Invalid/development candidate: {feedback}", proposal?.Assembly));
                if (accepted is not null) break;
            }
        }

        var sealedPassed = sealedResults.Count(Passes);
        var controlCorrect = noPlasticity.Any(Passes) || noFeedback.Any(Passes);
        var controlsModified = noPlasticity.Any(x => x.ProgramWrites != 0) ||
                               noFeedback.Any(x => x.ProgramWrites != 0);
        var passed = accepted is not null && development.All(Passes) &&
            sealedPassed == task.SealedCoefficients.Count && !controlCorrect && !controlsModified;

        return new Experiment003BReport(
            "003B - Core-Synthesized Learning Policy / Sealed Generalization",
            seedProvider, policyProgrammer.Name,
            "Learner source is Core-authored, but no evidence of emergent meta-learning: " +
            "only bounded 0..15 parameter search and fixed three-neuron graph are evaluated.",
            neuronCount, task.Seed, passed, accepted is not null,
            sealedPassed, task.SealedCoefficients.Count,
            attempts, development, sealedResults, noPlasticity, noFeedback, accepted);
    }

    private static bool Passes(Experiment003BCase result) =>
        result.CoreFrozen && result.Converged && result.HoldoutPassed == result.HoldoutTotal &&
        result.FinalCoefficient == result.TargetCoefficient &&
        result.ProgramWrites > 0 && result.MachineFaults == 0 && !result.ProgramChangedDuringHoldout;

    private static Experiment003BCase RunCase(
        CompiledCorePlan seed, CompiledLearningPolicy policy, Experiment003BTask task,
        int neuronCount, byte targetCoefficient, string condition, bool plasticity, bool feedbackEnabled)
    {
        var machine = new NeuralMachine(new SimulationOptions
        {
            NeuronCount = neuronCount,
            DecayPerTick = 0f,
            SelfModificationEnabled = plasticity,
            MaximumEventsPerRun = 2048
        });
        foreach (var program in seed.Bytecodes)
        {
            machine.Core.InstallProgram(program.Key,
                program.Key == seed.IntermediateNeuron ? policy.Bytecode : program.Value,
                pinned: true);
        }
        foreach (var link in seed.SourcePlan.Connections)
            machine.Core.Connect(link.From, link.To, link.Strength);
        machine.Core.Freeze();

        var trace = new List<Experiment003BEpisode>();
        var streak = 0;
        var converged = false;
        var initial = machine.ReadProgram(seed.IntermediateNeuron)[policy.CoefficientAddress];
        for (var episode = 0; episode < task.MaximumEpisodes; episode++)
        {
            var input = task.TrainingInput(targetCoefficient, episode);
            var actual = ExecuteStimulus(machine, seed.InputNeuron, seed.OutputNeuron, input);
            var expected = Experiment003BTask.Expected(input, targetCoefficient);
            var correct = actual == expected;
            streak = correct ? streak + 1 : 0;
            if (feedbackEnabled)
            {
                machine.Environment.DeliverFeedback(seed.IntermediateNeuron, correct);
                machine.RunUntil(machine.CurrentTick + 1);
            }
            var stats = machine.GetStatistics();
            var coefficient = machine.ReadProgram(seed.IntermediateNeuron)[policy.CoefficientAddress];
            trace.Add(new Experiment003BEpisode(episode + 1, input, expected, actual, correct,
                coefficient, stats.ProgramWrites));
            if (stats.Faults != 0) break;
            if (streak >= task.RequiredCorrectStreak)
            {
                converged = true;
                break;
            }
        }

        // Held-out inputs have no feedback and must not mutate even through DATA execution.
        var before = machine.ReadProgram(seed.IntermediateNeuron);
        var writesBeforeHoldout = machine.GetStatistics().ProgramWrites;
        var heldOutPassed = 0;
        foreach (var input in task.HoldoutInputs)
        {
            var actual = ExecuteStimulus(machine, seed.InputNeuron, seed.OutputNeuron, input);
            if (actual == Experiment003BTask.Expected(input, targetCoefficient)) heldOutPassed++;
        }
        var endStats = machine.GetStatistics();
        var after = machine.ReadProgram(seed.IntermediateNeuron);
        return new Experiment003BCase(condition, targetCoefficient, machine.Core.IsFrozen,
            converged, trace.Count, heldOutPassed, task.HoldoutInputs.Count,
            initial, after[policy.CoefficientAddress], endStats.ProgramWrites, endStats.Faults,
            !before.SequenceEqual(after) || writesBeforeHoldout != endStats.ProgramWrites, trace);
    }

    private static byte ExecuteStimulus(NeuralMachine machine, int inputNeuron, int outputNeuron, byte input)
    {
        machine.Environment.Stimulate(inputNeuron, input);
        machine.RunUntil(machine.CurrentTick + 3);
        return machine.ReadMemory(outputNeuron)[0];
    }

    private static void VerifyInitialPolicy(CompiledLearningPolicy policy, SimulationOptions options)
    {
        foreach (var input in new byte[] { 21, 48, 108, 169, 204 })
        {
            var machine = new NeuralMachine(options with { NeuronCount = 2 });
            machine.Core.InstallProgram(0, policy.Bytecode);
            machine.Core.InstallProgram(1, Sink);
            machine.Core.Connect(0, 1, 1f);
            machine.Core.Freeze();
            machine.Environment.Stimulate(0, input);
            machine.RunUntil(2);
            var stats = machine.GetStatistics();
            if (stats.Faults != 0 || stats.ProgramWrites != 0 || stats.TransmittedSpikes != 1 ||
                machine.ReadMemory(1)[0] != unchecked((byte)(input - Experiment003BTask.InitialCoefficient)))
            {
                throw new FormatException($"Learning policy fails initial stage DATA probe for input {input}.");
            }
        }
    }

    private static void VerifySeed(CompiledCorePlan seed, SimulationOptions options)
    {
        foreach (var input in new byte[] { 21, 48, 108, 169, 204 })
        {
            var machine = new NeuralMachine(options with { SelfModificationEnabled = false });
            foreach (var program in seed.Bytecodes)
                machine.Core.InstallProgram(program.Key, program.Value);
            foreach (var link in seed.SourcePlan.Connections)
                machine.Core.Connect(link.From, link.To, link.Strength);
            machine.Core.Freeze();
            machine.Environment.Stimulate(seed.InputNeuron, input);
            machine.RunUntil(3);
            var stats = machine.GetStatistics();
            if (stats.Faults != 0 || stats.TransmittedSpikes != 2 ||
                machine.ReadMemory(seed.OutputNeuron)[0] != unchecked((byte)(input + 7)))
            {
                throw new FormatException("Experiment 003B requires a certified working Experiment 002 seed (x+7). ");
            }
        }
    }
}
