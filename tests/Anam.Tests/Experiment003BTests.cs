using System.Text.Json;
using Anam.Core;
using Anam.Engine;

namespace Anam.Tests;

/// <summary>Deterministic tests for 003B learning-policy synthesis and sealed evaluation.</summary>
internal static class Experiment003BTests
{
    public static async Task<int> RunAllAsync()
    {
        var tests = new (string Name, Func<Task> Test)[]
        {
            ("Finite-search fixture generalizes across unseen coefficients", ReferenceSearchPasses),
            ("No-plasticity and no-feedback controls cannot adapt", AblationsFail),
            ("Learning policy cannot POKE executable opcode", RejectsIllegalMutation),
            ("Only one coefficient may be mutated", RejectsMultipleWriteTargets),
            ("Core never retries after sealed-evaluation failure", SealedEvaluationNeverLeaks),
            ("Invalid development candidate receives feedback and retry", DevelopmentFeedbackAllowsRetry),
            ("Reference experiment is exactly deterministic", DeterministicReport),
            ("Real-provider JSON response parser works without network", ParsesModelResponse)
        };
        foreach (var (name, test) in tests)
        {
            try
            {
                await test();
                Console.WriteLine($"PASS {name}");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"FAIL {name}: {ex}");
                return 1;
            }
        }
        Console.WriteLine($"All {tests.Length} Experiment 003B tests passed.");
        return 0;
    }

    private static async Task<CorePlan> Seed() => await new ReferenceCoreProgrammer().ProposeAsync(
        new CoreRequest("", 1000, 512, 256, null, 1));

    private static async Task ReferenceSearchPasses()
    {
        var report = await new Experiment003BRunner().RunAsync(await Seed(),
            "reference 002", new ReferenceLearningPolicyProgrammer());
        Check(report.Passed, "Search did not pass development and all sealed coefficients.");
        Equal(5, report.SealedPassed);
        Equal(5, report.SealedTotal);
        Equal(2, report.Development.Count);
        Equal(1, report.Attempts.Count);
        foreach (var result in report.Development.Concat(report.Sealed))
        {
            Check(result.CoreFrozen && result.Converged && result.MachineFaults == 0,
                "Learner was not frozen, converged, or was fault-free.");
            Equal(result.TargetCoefficient, result.FinalCoefficient);
            Equal(5, result.HoldoutPassed);
            Check(result.ProgramWrites > 0, "Local code must actually self-modify.");
            Check(!result.ProgramChangedDuringHoldout, "Holdout changed the program.");
        }
    }

    private static async Task AblationsFail()
    {
        var report = await new Experiment003BRunner().RunAsync(await Seed(),
            "reference", new ReferenceLearningPolicyProgrammer());
        Equal(5, report.NoPlasticity.Count);
        Equal(5, report.NoFeedback.Count);
        foreach (var result in report.NoPlasticity.Concat(report.NoFeedback))
        {
            Equal(0L, result.ProgramWrites);
            Equal((byte)4, result.FinalCoefficient);
            Equal(0, result.HoldoutPassed);
            Check(!result.Converged, "Ablation unexpectedly converged.");
        }
    }

    private static async Task RejectsIllegalMutation()
    {
        var reference = (await new ReferenceLearningPolicyProgrammer().ProposeAsync(
            new LearningPolicyRequest(1, 512, 128, 20, null))).Assembly;
        var illegal = reference.Replace("POKE coefficient R4", "POKE 0 R4", StringComparison.Ordinal);
        Throws<FormatException>(() => new LearningPolicyCompiler().Compile(illegal));
    }

    private static async Task RejectsMultipleWriteTargets()
    {
        var reference = (await new ReferenceLearningPolicyProgrammer().ProposeAsync(
            new LearningPolicyRequest(1, 512, 128, 20, null))).Assembly;
        var illegal = reference.Replace("POKE coefficient R4", "POKE coefficient R4\nPOKE 2 R4", StringComparison.Ordinal);
        Throws<FormatException>(() => new LearningPolicyCompiler().Compile(illegal));
    }

    private static async Task SealedEvaluationNeverLeaks()
    {
        var original = (await new ReferenceLearningPolicyProgrammer().ProposeAsync(
            new LearningPolicyRequest(1, 512, 128, 20, null))).Assembly;
        // Deliberately flawed, only searches 0..6: passes both development targets,
        // fails sealed targets above 6; no retry is allowed after observing them.
        var limited = original.Replace("CONST R6 15", "CONST R6 6", StringComparison.Ordinal);
        var provider = new CountingLearningPolicyProgrammer(_ => new LearningPolicyProposal(limited));
        var report = await new Experiment003BRunner().RunAsync(await Seed(), "reference", provider,
            maximumAttempts: 3);
        Equal(1, provider.Calls);
        Equal(1, report.Attempts.Count);
        Check(report.DevelopmentPassed, "The limited search should pass both development targets.");
        Check(!report.Passed && report.SealedPassed < report.SealedTotal,
            "Sealed generalization failure was not detected.");
    }

    private static async Task DevelopmentFeedbackAllowsRetry()
    {
        var original = (await new ReferenceLearningPolicyProgrammer().ProposeAsync(
            new LearningPolicyRequest(1, 512, 128, 20, null))).Assembly;
        var provider = new CountingLearningPolicyProgrammer(request =>
        {
            if (request.AttemptNumber == 1)
                return new LearningPolicyProposal("HALT");
            Check(!string.IsNullOrWhiteSpace(request.PreviousDevelopmentFeedback),
                "Development feedback was not given before retry.");
            return new LearningPolicyProposal(original);
        });
        var report = await new Experiment003BRunner().RunAsync(await Seed(), "reference", provider);
        Check(report.Passed, "Retry with correct candidate should pass.");
        Equal(2, provider.Calls);
        Equal(2, report.Attempts.Count);
        Check(!report.Attempts[0].DevelopmentPassed && report.Attempts[1].DevelopmentPassed,
            "Development retry was not tracked.");
    }

    private static async Task DeterministicReport()
    {
        var plan = await Seed();
        var runner = new Experiment003BRunner();
        var a = await runner.RunAsync(plan, "reference", new ReferenceLearningPolicyProgrammer());
        var b = await runner.RunAsync(plan, "reference", new ReferenceLearningPolicyProgrammer());
        Equal(JsonSerializer.Serialize(a), JsonSerializer.Serialize(b));
    }

    private static async Task ParsesModelResponse()
    {
        var expected = await new ReferenceLearningPolicyProgrammer().ProposeAsync(
            new LearningPolicyRequest(1, 512, 128, 20, null));
        using var http = new HttpClient(new FakeChatHandler(JsonSerializer.Serialize(expected)));
        var model = new OpenAiCompatibleLearningPolicyProgrammer(http,
            new Uri("http://127.0.0.1:11434/v1/chat/completions"), "test", null);
        var result = await model.ProposeAsync(new LearningPolicyRequest(1, 512, 128, 20, null));
        Equal(expected.Assembly, result.Assembly);
        new LearningPolicyCompiler().Compile(result.Assembly);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"Expected {expected}, got {actual}.");
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }
}
