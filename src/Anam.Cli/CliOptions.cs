namespace Anam.Cli;

/// <summary>Validated command-line options for both experiments.</summary>
internal sealed record CliOptions(
    int Experiment,
    int Neurons,
    string Provider,
    string? Model,
    string? Endpoint,
    int Attempts,
    string? ReportFile,
    string? SeedPlanFile,
    string Phase,
    int Seed)
{
    public static CliOptions Parse(string[] args)
    {
        var experiment = 1;
        var neurons = 1_000;
        var provider = "reference";
        string? model = null;
        string? endpoint = null;
        string? report = null;
        string? seedPlanFile = null;
        var attempts = 3;
        var phase = "a";
        var seed = 3003;
        for (var i = 0; i < args.Length; i++)
        {
            var argument = args[i];
            if (int.TryParse(argument, out var positionalNeurons) && i == 0)
            {
                neurons = positionalNeurons;
                continue;
            }

            if (!argument.StartsWith("--", StringComparison.Ordinal) || ++i >= args.Length)
            {
                throw new ArgumentException($"Expected '--option value', found '{argument}'.");
            }

            var value = args[i];
            switch (argument)
            {
                case "--experiment":
                    if (value.Equals("6f", StringComparison.OrdinalIgnoreCase)) experiment = 9;
                    else if (value.Equals("6e", StringComparison.OrdinalIgnoreCase)) experiment = 8;
                    else if (value.Equals("6d", StringComparison.OrdinalIgnoreCase)) experiment = 7;
                    else if (!int.TryParse(value, out experiment)) throw new ArgumentException("Invalid experiment.");
                    break;
                case "--neurons":
                    if (!int.TryParse(value, out neurons)) throw new ArgumentException("Invalid number of neurons.");
                    break;
                case "--provider": provider = value.ToLowerInvariant(); break;
                case "--model": model = value; break;
                case "--endpoint": endpoint = value; break;
                case "--attempts":
                    if (!int.TryParse(value, out attempts)) throw new ArgumentException("Invalid attempt count.");
                    break;
                case "--report": report = value; break;
                case "--plan": seedPlanFile = value; break;
                case "--phase": phase = value.ToLowerInvariant(); break;
                case "--seed":
                    if (!int.TryParse(value, out seed)) throw new ArgumentException("Invalid seed.");
                    break;
                default: throw new ArgumentException($"Unknown option '{argument}'.");
            }
        }

        if (experiment is 7 or 8 or 9 && !args.Contains("--neurons")) neurons = 8;
        if (experiment == 6 && !args.Contains("--neurons")) neurons = 255;
        if (experiment is not (1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9) || neurons < 3 || neurons > 1_000_000 ||
            attempts < 1 || attempts > 20 ||
            (provider is not ("llm" or "reference") && !(experiment is 3 or 4 or 5 && provider == "replay") && !(experiment is 4 or 5 && provider == "codex")) ||
            (provider == "replay" && string.IsNullOrWhiteSpace(seedPlanFile)) ||
            (experiment is not (3 or 4 or 5 or 6 or 7 or 8 or 9) && phase != "a") ||
            (experiment is 3 or 4 && phase is not ("a" or "b")) ||
            (experiment == 3 && phase == "b" && provider == "replay") || seed <= 0 ||
            (experiment is 7 or 8 && (neurons != 8 || provider != "reference" || phase is not ("a" or "b" or "c" or "d" or "all"))) ||
            (experiment == 9 && (neurons != 8 || provider != "reference" || phase is not ("primary" or "controlled" or "transfer"))) ||
            (experiment == 6 && (neurons != 255 || provider != "reference" || phase is not ("a" or "b" or "c"))) ||
            (experiment == 5 && (neurons != 1000 || provider is not ("reference" or "codex" or "replay") || phase is not ("a" or "all"))) ||
            (experiment == 4 && (neurons != 1000 || (phase == "b" ? provider is not ("codex" or "replay") : provider != "reference"))))
        {
            throw new ArgumentException("Invalid options: 006D uses --experiment 6d, eight neurons, phase a/b/c/d/all, reference only; 006 requires 255 neurons, phase a/b/c, provider reference; 005 requires 1000 neurons, --phase a/all, --provider reference/codex/replay (replay needs --plan); 004 requires --experiment 4 --phase a --provider reference OR --phase b --provider codex, exactly 1000 neurons. Legacy experiment 1/2/3; use --phase b for 003B; neurons 3..1000000; provider llm/reference (or replay with --plan for 003A); attempts 1..20; --seed positive.");
        }

        return new CliOptions(experiment, neurons, provider, model, endpoint, attempts, report, seedPlanFile, phase, seed);
    }
}
