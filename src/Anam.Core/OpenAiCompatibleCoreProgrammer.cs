using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Anam.Core;

/// <summary>Calls a real model through a configurable OpenAI-compatible chat-completions endpoint.</summary>
public sealed class OpenAiCompatibleCoreProgrammer : ICoreProgrammer
{
    private readonly HttpClient _client;
    private readonly Uri _endpoint;
    private readonly string _model;
    private readonly string? _apiKey;

    /// <inheritdoc />
    public string Name => $"llm:{_model}";

    /// <summary>Creates a provider. A null key supports local compatible servers such as Ollama.</summary>
    public OpenAiCompatibleCoreProgrammer(HttpClient client, Uri endpoint, string model, string? apiKey)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
        _model = !string.IsNullOrWhiteSpace(model) ? model : throw new ArgumentException("Model is required.", nameof(model));
        _apiKey = apiKey;
    }

    /// <inheritdoc />
    public async Task<CorePlan> ProposeAsync(CoreRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var system = "You are Anam Core, a low-level program synthesizer for isolated virtual neural microcontrollers. " +
            "Return ONLY a JSON object. Do not include markdown, comments outside the assembly strings, or prose. " +
            "Schema: {\"inputNeuron\":number,\"outputNeuron\":number,\"neurons\":[{\"id\":number,\"assembly\":string}]," +
            "\"connections\":[{\"from\":number,\"to\":number,\"strength\":1.0}]}. " +
            "Assembly is newline-separated, one instruction per line; registers R0..R7. " +
            "Valid opcodes: NOP, READ reg, CONST reg byte, MOV dest src, ADD dest src, SUB dest src, " +
            "GT dest left right, JZ reg label, JMP label, SEND reg, LDR reg address, STR address reg, YIELD, HALT. " +
            "ADD dest src has EXACTLY TWO register operands and means dest = (dest + src) mod 256. " +
            "SUB dest src has EXACTLY TWO register operands and means dest = (dest - src) mod 256. " +
            "Neither ADD nor SUB accepts a third register or an immediate literal. CONST loads a literal into a register. " +
            "Every neuron must READ its incoming spike before using it; LDR reads local RAM, not the spike. " +
            "READ reads the incoming spike into the requested register. SEND emits " +
            "the register value to all outgoing synapses. Program execution starts at instruction zero " +
            "for each received spike; registers reset each time, local RAM persists. " +
            "Only write virtual-ISA assembly, not C#, Python or x86 code. " +
            "Choose distinct neuron IDs and directed synapses, do not assign more than one role to a neuron. " +
            "The receiver at the end must store the final byte using STR 0 Rn. " +
            "Every assembly string MUST end with a separate HALT or YIELD instruction, including sending neurons. " +
            "SEND does not terminate execution. Falling off the end of a program is a VM fault. " +
            "Before returning JSON, check every instruction operand count and every program termination.";

        var user = $"Attempt: {request.AttemptNumber}\n" +
            $"Number of available neurons: {request.NeuronCount} (IDs 0 to {request.NeuronCount - 1})\n" +
            $"Maximum compiled program bytes per neuron: {request.ProgramLimitBytes}\n" +
            $"Neuron RAM bytes: {request.MemoryBytes}\n" +
            $"Task: {request.TaskDescription}\n" +
            (request.PreviousFeedback is null ? "No previous attempt." :
                $"Previous candidate failed training validation. Correct the issue: {request.PreviousFeedback}");

        var payloadOptions = new Dictionary<string, object>
        {
            ["model"] = _model,
            ["stream"] = false,
            ["messages"] = new[]
            {
                new { role = "system", content = system },
                new { role = "user", content = user }
            }
        };
        // Local compatible servers support constrained JSON and low-variance synthesis.
        // Leave cloud payloads unchanged, since their sampling options can differ.
        if (_endpoint.IsLoopback)
        {
            payloadOptions["temperature"] = 0;
            payloadOptions["response_format"] = new { type = "json_object" };
        }

        var payload = JsonSerializer.Serialize(payloadOptions);
        using var message = new HttpRequestMessage(HttpMethod.Post, _endpoint)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        if (!string.IsNullOrWhiteSpace(_apiKey))
        {
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        }

        using var response = await _client.SendAsync(message, HttpCompletionOption.ResponseContentRead, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (body.Length > 512_000) throw new InvalidOperationException("Model response exceeds configured safety limit.");
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Core provider returned {(int)response.StatusCode}: {body[..Math.Min(body.Length, 500)]}");
        }

        using var envelope = JsonDocument.Parse(body);
        var content = envelope.RootElement.GetProperty("choices")[0]
            .GetProperty("message").GetProperty("content").GetString();
        if (string.IsNullOrWhiteSpace(content)) throw new FormatException("Core returned an empty proposal.");
        content = content.Trim();
        if (content.StartsWith("```", StringComparison.Ordinal))
        {
            var start = content.IndexOf('\n');
            var end = content.LastIndexOf("```", StringComparison.Ordinal);
            if (start < 0 || end <= start) throw new FormatException("Malformed code-fenced model response.");
            content = content[(start + 1)..end].Trim();
        }

        var proposal = JsonSerializer.Deserialize<CorePlan>(content,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return proposal ?? throw new FormatException("Core model did not return a valid plan object.");
    }
}
