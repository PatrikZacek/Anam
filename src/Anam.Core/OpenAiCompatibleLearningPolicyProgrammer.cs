using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Anam.Core;

/// <summary>Uses a real OpenAI-compatible LLM (including Ollama) to synthesize learning microcode.</summary>
public sealed class OpenAiCompatibleLearningPolicyProgrammer : ILearningPolicyProgrammer
{
    private readonly HttpClient _http;
    private readonly Uri _endpoint;
    private readonly string _model;
    private readonly string? _apiKey;

    /// <inheritdoc />
    public string Name => $"llm:{_model}";

    /// <summary>Initializes a real Core model; local endpoints require no API key.</summary>
    public OpenAiCompatibleLearningPolicyProgrammer(HttpClient http, Uri endpoint, string model, string? apiKey)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
        _model = !string.IsNullOrWhiteSpace(model) ? model : throw new ArgumentException("Model required.", nameof(model));
        _apiKey = apiKey;
    }

    /// <inheritdoc />
    public async Task<LearningPolicyProposal> ProposeAsync(LearningPolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var system = "You are the INITIAL Anam Core. Write a small, reusable local learning program " +
            "for a simulated neuron, as one assembly text string in JSON: {\"assembly\":\"...\"}. " +
            "No prose, markdown, C#, Python, or x86. You may NOT see hidden evaluation coefficients. " +
            "Your program will be compiled and installed ONCE, then Core will be permanently frozen. " +
            "It must respond to future feedback autonomously on the virtual neuron. " +
            "All registers R0..R7 reset on EVERY event; RAM LDR/STR persists; program bytes persist. " +
            "An incoming DATA event has KIND=0 and READ returns the stage input. " +
            "An incoming FEEDBACK event has KIND=1, READ gives 1 (correct) or 0 (incorrect). " +
            "On DATA: calculate incoming byte MINUS a mutable CONST coefficient, SEND result, HALT. " +
            "On FEEDBACK success: keep coefficient unchanged. On failure: autonomously try a new " +
            "candidate coefficient. Initially coefficient=4; hidden target belongs to 0..15 and " +
            "can be LOWER or HIGHER; correctness is the ONLY error information. " +
            "Do not hardcode an unknown target. Have a finite complete search strategy that " +
            "can test both directions within the episode budget; avoid repeated guesses. " +
            "Include a line exactly like 'coefficient: CONST R1 4' in DATA computation, " +
            "and POKE exclusively that constant's immediate via symbolic address 'coefficient'. " +
            "Use PEEK reg coefficient to read the current byte. Never write other code bytes. " +
            "Instructions (each line separate): KIND reg; READ reg; PEEK reg label; " +
            "POKE label reg; CONST reg byte; ADD dest src; SUB dest src; MOV dest src; " +
            "GT dest left right; JZ reg label (JUMPS when reg==0); JMP label; " +
            "LDR reg address; STR address reg; SEND reg; HALT. " +
            "ADD/SUB byte arithmetic wraps mod 256. GT writes 1 when left>right else 0. " +
            "JZ uses a label, not an immediate; labels can be on their own line or precede an instruction. " +
            "Each event restarts at bytecode address 0 with zeroed registers; no stack, no external system calls. " +
            "The environment sends exactly one separate FEEDBACK event after every computed output. " +
            "Make all control paths terminate with HALT; no unbounded loops. " +
            $"Maximum program bytes {request.MaximumProgramBytes}; instructions per event {request.InstructionBudget}.";
        var user = $"Attempt {request.AttemptNumber}. The environment may require ANY subtract coefficient 0..15. " +
            $"All targets are unknown at runtime, starting coefficient is 4. " +
            $"You have at most {request.MaximumEpisodes} episodes to adapt, with only 1-bit feedback. " +
            "Return solely a JSON object with one string property 'assembly' containing real newlines as escaped \\n. " +
            (request.PreviousDevelopmentFeedback is null ? "" :
                $"Previous policy failed DEVELOPMENT probes only: {request.PreviousDevelopmentFeedback}");
        var local = _endpoint.IsLoopback;
        var payload = JsonSerializer.Serialize(new
        {
            model = _model,
            stream = false,
            messages = new[] { new { role = "system", content = system }, new { role = "user", content = user } },
            temperature = local ? 0 : (int?)null,
            format = local ? "json" : null
        }, new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull });
        using var message = new HttpRequestMessage(HttpMethod.Post, _endpoint)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        if (!local && !string.IsNullOrWhiteSpace(_apiKey))
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        using var response = await _http.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (content.Length > 256_000) throw new FormatException("Model response exceeds 256 KB.");
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Core HTTP {(int)response.StatusCode}: {content[..Math.Min(content.Length, 500)]}");
        using var json = JsonDocument.Parse(content);
        var text = json.RootElement.GetProperty("choices")[0].GetProperty("message")
            .GetProperty("content").GetString()?.Trim();
        if (string.IsNullOrWhiteSpace(text)) throw new FormatException("Core returned no policy.");
        if (text.StartsWith("```", StringComparison.Ordinal))
        {
            var start = text.IndexOf('\n');
            var end = text.LastIndexOf("```", StringComparison.Ordinal);
            if (start < 0 || end <= start) throw new FormatException("Malformed model code fence.");
            text = text[(start + 1)..end].Trim();
        }
        var proposal = JsonSerializer.Deserialize<LearningPolicyProposal>(text,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (string.IsNullOrWhiteSpace(proposal?.Assembly))
            throw new FormatException("Model response must contain a nonempty 'assembly' string.");
        return proposal;
    }
}
