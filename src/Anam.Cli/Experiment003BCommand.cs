using System.Text.Json;
using Anam.Core;

namespace Anam.Cli;

/// <summary>CLI entry point for Core-synthesized local learning, followed by sealed tests.</summary>
internal static class Experiment003BCommand
{
    public static async Task<int> RunAsync(CliOptions options)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        var model = options.Model ?? Environment.GetEnvironmentVariable("ANAM_LLM_MODEL") ??
            "qwen2.5-coder:7b";
        var endpoint = options.Endpoint ?? Environment.GetEnvironmentVariable("ANAM_LLM_ENDPOINT") ??
            "http://127.0.0.1:11434/v1/chat/completions";
        var key = Environment.GetEnvironmentVariable("ANAM_LLM_API_KEY") ??
            Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        CorePlan initialPlan;
        string source;
        if (!string.IsNullOrWhiteSpace(options.SeedPlanFile))
        {
            var json = await File.ReadAllTextAsync(Path.GetFullPath(options.SeedPlanFile));
            var saved = JsonSerializer.Deserialize<ExperimentReport>(json);
            if (saved is not { TrainingPassed: true, HeldOutPassed: true, FinalPlan: not null })
                throw new FormatException("--plan must reference a successful Experiment 002 report with FinalPlan.");
            initialPlan = saved.FinalPlan;
            source = $"replay:{saved.Provider}";
        }
        else
        {
            ICoreProgrammer seedCore = options.Provider == "reference"
                ? new ReferenceCoreProgrammer()
                : new OpenAiCompatibleCoreProgrammer(http, new Uri(endpoint), model, key);
            var seed = await new ExperimentRunner(seedCore).RunAsync(new ExperimentTask(),
                options.Neurons, options.Attempts);
            if (seed is not { TrainingPassed: true, HeldOutPassed: true, FinalPlan: not null })
                throw new InvalidOperationException("Experiment 002 bootstrap must pass before learning-policy synthesis.");
            initialPlan = seed.FinalPlan;
            source = seed.Provider;
        }

        ILearningPolicyProgrammer programmer = options.Provider == "reference"
            ? new ReferenceLearningPolicyProgrammer()
            : new OpenAiCompatibleLearningPolicyProgrammer(http, new Uri(endpoint), model, key);
        var task = new Experiment003BTask { Seed = options.Seed };
        var report = await new Experiment003BRunner().RunAsync(initialPlan, source,
            programmer, options.Neurons, options.Attempts, task);
        Console.WriteLine($"Anam — {report.Experiment}");
        Console.WriteLine($"Bootstrap: {report.SeedProvider}; learner: {report.PolicyProvider}");
        foreach (var attempt in report.Attempts)
            Console.WriteLine($"Core proposal #{attempt.Number}: " +
                $"{(attempt.DevelopmentPassed ? "DEV PASS" : "DEV FAIL")} - {attempt.Feedback}");
        Console.WriteLine($"Development: {(report.DevelopmentPassed ? "PASS" : "FAIL")}");
        foreach (var result in report.Sealed)
            Console.WriteLine($"Sealed case: coefficient={result.TargetCoefficient}, " +
                $"holdout={result.HoldoutPassed}/{result.HoldoutTotal}, writes={result.ProgramWrites}, " +
                $"converged={result.Converged}, frozen={result.CoreFrozen}");
        Console.WriteLine($"Sealed: {report.SealedPassed}/{report.SealedTotal}");
        Console.WriteLine($"Experiment 003B: {(report.Passed ? "PASS" : "FAIL")}");
        if (!string.IsNullOrWhiteSpace(options.ReportFile))
        {
            var path = Path.GetFullPath(options.ReportFile);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path,
                JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine($"Report: {path}");
        }
        return report.Passed ? 0 : 2;
    }
}
