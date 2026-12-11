using System.Text.Json;
using Anam.Cli;
using Anam.Core;
using Anam.Engine;

try
{
    if (args.Length == 2 && args[0] == "008a") return Experiment008ACommand.Run(args[1]);
    var options = CliOptions.Parse(args);
    if (options.Experiment == 9) return await Experiment006FCommand.RunAsync(options);
    if (options.Experiment == 8) return await Experiment006ECommand.RunAsync(options);
    if (options.Experiment == 7) return await Experiment006DCommand.RunAsync(options);
    if (options.Experiment == 6) return await Experiment006Command.RunAsync(options);
    if (options.Experiment == 5) return await Experiment005Command.RunAsync(options);
    if (options.Experiment == 4) return await Experiment004Command.RunAsync(options);
    if (options.Experiment == 3 && options.Phase == "b")
        return await Experiment003BCommand.RunAsync(options);
    if (options.Experiment == 3)
    {
        CorePlan initialPlan;
        string source;
        if (options.Provider == "replay")
        {
            var seedFile = Path.GetFullPath(options.SeedPlanFile!);
            var seedJson = await File.ReadAllTextAsync(seedFile);
            var prior = JsonSerializer.Deserialize<ExperimentReport>(seedJson);
            if (prior is not { TrainingPassed: true, HeldOutPassed: true, FinalPlan: not null })
                throw new FormatException("Replay requires a successful Experiment 002 JSON report containing FinalPlan.");
            initialPlan = prior.FinalPlan!;
            source = $"replay:{prior.Provider}";
        }
        else
        {
            // Initial Core programming happens ONCE; 003 has no model reference after this point.
            using var bootstrapHttp = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            ICoreProgrammer bootstrapCore;
            if (options.Provider == "reference")
            {
                bootstrapCore = new ReferenceCoreProgrammer();
            }
            else
            {
                var model = options.Model ?? Environment.GetEnvironmentVariable("ANAM_LLM_MODEL");
                if (string.IsNullOrWhiteSpace(model))
                    throw new ArgumentException("Specify --model or ANAM_LLM_MODEL for Core bootstrap.");
                var endpoint = options.Endpoint ?? Environment.GetEnvironmentVariable("ANAM_LLM_ENDPOINT") ??
                    "https://api.openai.com/v1/chat/completions";
                bootstrapCore = new OpenAiCompatibleCoreProgrammer(bootstrapHttp,
                    new Uri(endpoint, UriKind.Absolute), model,
                    Environment.GetEnvironmentVariable("ANAM_LLM_API_KEY") ??
                    Environment.GetEnvironmentVariable("OPENAI_API_KEY"));
            }

            var bootstrapReport = await new ExperimentRunner(bootstrapCore)
                .RunAsync(new ExperimentTask(), options.Neurons, options.Attempts);
            if (bootstrapReport is not { TrainingPassed: true, HeldOutPassed: true, FinalPlan: not null })
            {
                Console.Error.WriteLine("Core bootstrap failed Experiment 002; Experiment 003 cannot begin.");
                foreach (var attempt in bootstrapReport.Attempts)
                    Console.Error.WriteLine($"Attempt {attempt.Number}: {attempt.Feedback}");
                return 2;
            }
            initialPlan = bootstrapReport.FinalPlan!;
            source = bootstrapReport.Provider;
        }

        var experiment3 = new Experiment003Runner().Run(initialPlan, source, options.Neurons);
        Console.WriteLine($"Anam — {experiment3.Experiment} (bootstrap: {experiment3.SeedProvider})");
        Console.WriteLine("Core was irreversibly frozen before feedback-driven training.");
        foreach (var outcome in new[] { experiment3.Adaptive, experiment3.NoPlasticity, experiment3.NoFeedback })
        {
            Console.WriteLine($"{outcome.Condition}: converged={outcome.Converged}, " +
                $"holdout={outcome.HeldOutPassed}/{outcome.HeldOutTotal}, " +
                $"parameter={outcome.InitialCoefficient}->{outcome.FinalCoefficient}, " +
                $"self-writes={outcome.Statistics.ProgramWrites}, episodes={outcome.Episodes}");
        }
        Console.WriteLine($"Experiment 003A: {(experiment3.Passed ? "PASS" : "FAIL")}");
        if (!string.IsNullOrWhiteSpace(options.ReportFile))
        {
            var path = Path.GetFullPath(options.ReportFile);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path,
                JsonSerializer.Serialize(experiment3, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine($"Report: {path}");
        }
        return experiment3.Passed ? 0 : 2;
    }

    if (options.Experiment == 1)
    {
        var machine = new NeuralMachine(new SimulationOptions { NeuronCount = options.Neurons, DecayPerTick = 0f });
        byte[] relay = [(byte)OpCode.ReadSpike, 0, (byte)OpCode.Transmit, 0, (byte)OpCode.Yield];
        byte[] sink = [(byte)OpCode.ReadSpike, 0, (byte)OpCode.StoreMemory, 0, 0, (byte)OpCode.Yield];
        machine.Core.InstallProgram(0, relay);
        machine.Core.InstallProgram(1, relay);
        machine.Core.InstallProgram(2, sink);
        machine.Core.Connect(0, 1, 1f);
        machine.Core.Connect(1, 2, 1f);
        machine.Core.Stimulate(0, 125);
        machine.RunUntil(3);
        Console.WriteLine("Anam — Experiment 001");
        Console.WriteLine($"Neuron 2, memory[0] = {machine.ReadMemory(2)[0]}");
        Console.WriteLine(JsonSerializer.Serialize(machine.GetStatistics(), new JsonSerializerOptions { WriteIndented = true }));
        return 0;
    }

    using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
    ICoreProgrammer programmer;
    if (options.Provider == "reference")
    {
        programmer = new ReferenceCoreProgrammer();
    }
    else
    {
        var model = options.Model ?? Environment.GetEnvironmentVariable("ANAM_LLM_MODEL");
        if (string.IsNullOrWhiteSpace(model))
        {
            throw new ArgumentException("Specify --model or ANAM_LLM_MODEL for the real AI Core.");
        }

        var endpoint = options.Endpoint ?? Environment.GetEnvironmentVariable("ANAM_LLM_ENDPOINT") ??
            "https://api.openai.com/v1/chat/completions";
        programmer = new OpenAiCompatibleCoreProgrammer(http, new Uri(endpoint, UriKind.Absolute), model,
            Environment.GetEnvironmentVariable("ANAM_LLM_API_KEY") ??
            Environment.GetEnvironmentVariable("OPENAI_API_KEY"));
    }

    var report = await new ExperimentRunner(programmer)
        .RunAsync(new ExperimentTask(), options.Neurons, options.Attempts);
    Console.WriteLine($"Anam — Experiment 002 ({report.Provider})");
    foreach (var attempt in report.Attempts)
    {
        Console.WriteLine($"Attempt {attempt.Number}: {(attempt.PassedTraining ? "PASS" : "FAIL")} - {attempt.Feedback}");
    }

    Console.WriteLine($"Training: {(report.TrainingPassed ? "PASS" : "FAIL")}");
    Console.WriteLine($"Held-out: {report.HeldOutPassedCount}/{report.HeldOutTotal} " +
        $"({(report.HeldOutPassed ? "PASS" : "FAIL")})");
    Console.WriteLine(report.FinalPlan is null ? "No accepted program." :
        $"Programmed neurons: {string.Join(", ", report.FinalPlan.Neurons.Select(n => n.Id))}");
    if (!string.IsNullOrWhiteSpace(options.ReportFile))
    {
        var path = Path.GetFullPath(options.ReportFile);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path,
            JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"Report: {path}");
    }

    return report.TrainingPassed && report.HeldOutPassed ? 0 : 2;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Anam error: {ex.Message}");
    return 1;
}
