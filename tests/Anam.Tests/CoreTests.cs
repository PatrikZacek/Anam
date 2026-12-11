using System.Text.Json;
using Anam.Core;
using Anam.Engine;

namespace Anam.Tests;

/// <summary>Closed-network integration and isolation checks for Experiment 002.</summary>
internal static class CoreTests
{
    public static async Task<int> RunAllAsync()
    {
        var tests = new (string Name, Func<Task> Test)[]
        {
            ("Assembler emits valid executable bytecode", AssemblerRoundTrip),
            ("Assembler rejects invalid operands and branch labels", RejectsInvalidPrograms),
            ("Verifier rejects jumps into instruction payloads", RejectsInvalidJumpTargets),
            ("1000-neuron reference circuit passes training and holdout", ReferenceCircuitWorks),
            ("Core feedback allows retry of invalid proposals", RecoversFromBrokenProposal),
            ("Graph validator rejects illegal cross-links", RejectsInvalidGraph),
            ("Stage probes prevent a fake distributed function", RequiresBothStages),
            ("LLM adapter correctly parses simulated real-model response", ParsesModelResponse),
            ("Local JSON settings preserve cloud payload and authentication", PreservesCloudPayload),
            ("Two identical experiments produce identical reports", DeterministicReport)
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

        Console.WriteLine($"All {tests.Length} Experiment 002 tests passed.");
        return 0;
    }

    private static Task AssemblerRoundTrip()
    {
        var assembler = new BytecodeAssembler();
        var program = assembler.Assemble("loop: READ R0\nCONST R1 11\nADD R0 R1\nSEND R0\nHALT");
        new BytecodeVerifier().Verify(program);
        Equal(11, program.Length);
        var machine = new NeuralMachine(new SimulationOptions { NeuronCount = 3, DecayPerTick = 0f });
        machine.Core.InstallProgram(0, program);
        machine.Core.InstallProgram(1, assembler.Assemble("READ R0\nSTR 0 R0\nHALT"));
        machine.Core.Connect(0, 1, 1f);
        machine.Core.Stimulate(0, 7);
        machine.RunUntil(2);
        Equal((byte)18, machine.ReadMemory(1)[0]);
        return Task.CompletedTask;
    }

    private static Task RejectsInvalidPrograms()
    {
        var assembler = new BytecodeAssembler();
        Throws<FormatException>(() => assembler.Assemble("READ R9\nHALT"));
        Throws<FormatException>(() => assembler.Assemble("JMP nowhere"));
        Throws<FormatException>(() => assembler.Assemble("READ R0\nSEND R0", maximumBytes: 2));
        return Task.CompletedTask;
    }

    private static Task RejectsInvalidJumpTargets()
    {
        Throws<FormatException>(() => new BytecodeVerifier().Verify([(byte)OpCode.Jump, 1, 0, (byte)OpCode.Halt]));
        return Task.CompletedTask;
    }

    private static async Task ReferenceCircuitWorks()
    {
        var report = await new ExperimentRunner(new ReferenceCoreProgrammer())
            .RunAsync(new ExperimentTask());
        True(report.TrainingPassed, "Reference Core failed training.");
        True(report.HeldOutPassed, "Reference Core failed held-out generalization.");
        Equal(1, report.Attempts.Count);
        Equal(3, report.FinalPlan!.Neurons.Count);
        Equal(5, report.HeldOutPassedCount);
    }

    private static async Task RecoversFromBrokenProposal()
    {
        var reference = await new ReferenceCoreProgrammer().ProposeAsync(
            new CoreRequest("", 1000, 512, 256, null, 1));
        var generator = new DelegatingCoreProgrammer(request => request.AttemptNumber == 1
            ? reference with { Connections = [new SynapseProposal(1, 1, 1f)] }
            : reference);
        var report = await new ExperimentRunner(generator).RunAsync(new ExperimentTask(), maximumAttempts: 3);
        True(report.HeldOutPassed, "Retry failed to recover.");
        Equal(2, report.Attempts.Count);
        True(!report.Attempts[0].PassedTraining, "Broken graph was incorrectly accepted.");
        True(report.Attempts[1].PassedTraining, "Second attempt was not accepted.");
    }

    private static async Task RejectsInvalidGraph()
    {
        var original = await new ReferenceCoreProgrammer().ProposeAsync(
            new CoreRequest("", 1000, 512, 256, null, 1));
        var invalid = original with { Connections =
            [new SynapseProposal(original.InputNeuron, original.OutputNeuron, 1f),
             new SynapseProposal(original.OutputNeuron, original.InputNeuron, 1f)] };
        Throws<FormatException>(() => new CorePlanCompiler().Compile(invalid, new SimulationOptions()));
    }

    private static async Task RequiresBothStages()
    {
        var reference = await new ReferenceCoreProgrammer().ProposeAsync(
            new CoreRequest("", 1000, 512, 256, null, 1));
        var broken = reference with
        {
            Neurons = reference.Neurons.Select((n, i) => i == 1
                ? n with { Assembly = "READ R0\nSEND R0\nHALT" } : n).ToArray()
        };
        var report = await new ExperimentRunner(new DelegatingCoreProgrammer(_ => broken))
            .RunAsync(new ExperimentTask(), maximumAttempts: 1);
        True(!report.TrainingPassed, "A relay was incorrectly accepted as a computing stage.");
        True(report.Attempts[0].Feedback.Contains("Stage B", StringComparison.Ordinal),
            "Training stage diagnostic missing.");
    }

    private static async Task ParsesModelResponse()
    {
        var plan = await new ReferenceCoreProgrammer().ProposeAsync(
            new CoreRequest("", 1000, 512, 256, null, 1));
        var handler = new FakeChatHandler(JsonSerializer.Serialize(plan));
        using var http = new HttpClient(handler);
        var provider = new OpenAiCompatibleCoreProgrammer(http,
            new Uri("http://localhost:9999/v1/chat/completions"), "test-model", null);
        var parsed = await provider.ProposeAsync(new CoreRequest("test", 1000, 512, 256, null, 1));
        Equal(plan.InputNeuron, parsed.InputNeuron);
        Equal(plan.Neurons[0].Assembly, parsed.Neurons[0].Assembly);
        Equal(plan.Connections.Count, parsed.Connections.Count);
        True(handler.LastAuthorization is null, "Local request unexpectedly sent credentials.");
        using var payload = JsonDocument.Parse(handler.LastPayload!);
        Equal(0, payload.RootElement.GetProperty("temperature").GetInt32());
        Equal("json_object", payload.RootElement.GetProperty("response_format").GetProperty("type").GetString());
    }

    private static async Task PreservesCloudPayload()
    {
        var plan = await new ReferenceCoreProgrammer().ProposeAsync(
            new CoreRequest("", 1000, 512, 256, null, 1));
        var handler = new FakeChatHandler(JsonSerializer.Serialize(plan));
        using var http = new HttpClient(handler);
        var provider = new OpenAiCompatibleCoreProgrammer(http,
            new Uri("https://example.com/v1/chat/completions"), "cloud-test", "fake-test-key");
        await provider.ProposeAsync(new CoreRequest("test", 1000, 512, 256, null, 1));
        Equal("Bearer fake-test-key", handler.LastAuthorization);
        using var payload = JsonDocument.Parse(handler.LastPayload!);
        True(!payload.RootElement.TryGetProperty("temperature", out _), "Cloud sampling was changed.");
        True(!payload.RootElement.TryGetProperty("response_format", out _), "Cloud format was changed.");
    }
    private static async Task DeterministicReport()
    {
        var runner = new ExperimentRunner(new ReferenceCoreProgrammer());
        var a = await runner.RunAsync(new ExperimentTask(), 1000);
        var b = await runner.RunAsync(new ExperimentTask(), 1000);
        Equal(JsonSerializer.Serialize(a), JsonSerializer.Serialize(b));
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"Expected {expected}, got {actual}.");
        }
    }

    private static void True(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Expected exception {typeof(T).Name}.");
    }
}
