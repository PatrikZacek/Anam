using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Serialization;
using Anam.Playground;
using Anam.Playground.Circuits;

// The page calls the exports below. Main only has to exist so the runtime starts.
return 0;

/// <summary>
/// Thin JavaScript adapter over <see cref="PlaygroundSession"/>. Every call returns JSON:
/// { "ok": true, ... } or { "ok": false, "code": "...", "message": "..." }.
/// </summary>
[SupportedOSPlatform("browser")]
public static partial class PlaygroundExports
{
    private static PlaygroundSession session = new();

    [JSExport] public static string Predict(int cue) => Run(() => new { decision = session.Predict(cue), learner = session.Single.View });
    [JSExport] public static string Observe(int action) => Run(() => new { feedback = session.Observe(action), learner = session.Single.View });
    [JSExport] public static string NewRule() => Run(() => new { learner = session.NewRule() });
    [JSExport] public static string StartOver() => Run(() => new { learner = session.StartOver() });
    [JSExport] public static string Split() => Run(() => { var (a, b) = session.SplitCopies(); return new { a, b }; });
    [JSExport] public static string Rewind() => Run(() => { var (a, b) = session.Rewind(); return new { a, b }; });
    [JSExport] public static string Rejoin() => Run(() => new { learner = session.Rejoin() });

    [JSExport]
    public static string PredictBoth(int cue) => Run(() =>
    {
        var (a, b) = session.PredictBoth(cue);
        return new { a, b };
    });

    [JSExport]
    public static string ObserveBoth(int action) => Run(() =>
    {
        var (a, b) = session.ObserveBoth(action);
        return new { a, b, learnerA = session.CopyA.View, learnerB = session.CopyB.View };
    });

    /// <summary>Instruction-level recording of the last card or lesson; trace is null when there is none.</summary>
    [JSExport] public static string Trace(string who, string kind) => Run(() => new { trace = session.Trace(who, kind) });

    /// <summary>The decoded program and the names of the RAM cells it uses. Static; fetched once.</summary>
    [JSExport] public static string Program() => Run(() => new { lines = NeuronTrace.Program, ram = NeuronTrace.RamNames.ToDictionary(p => p.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), p => p.Value) });

    [JSExport] public static string Runtime() => Run(() => new { dotnet = Environment.Version.ToString() });

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private static string Run(Func<object> action)
    {
        try
        {
            var result = action();
            var payload = JsonSerializer.SerializeToNode(result, result.GetType(), Json)!.AsObject();
            payload["ok"] = true;
            return payload.ToJsonString(Json);
        }
        catch (PlaygroundRuleException rule)
        {
            return JsonSerializer.Serialize(new { ok = false, code = rule.Code, message = rule.Message }, Json);
        }
        catch (Exception error)
        {
            return JsonSerializer.Serialize(new { ok = false, code = "runtime", message = error.Message }, Json);
        }
    }
}

/// <summary>
/// Thin JavaScript adapter over <see cref="CircuitSession"/> for the Circuit Designer page. Same JSON envelope as
/// <see cref="PlaygroundExports"/>. C# owns assembly, validation, execution and replay; the page owns the design.
/// </summary>
[SupportedOSPlatform("browser")]
public static partial class CircuitExports
{
    private static readonly CircuitSession session = new();

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        MaxDepth = 16,
    };

    /// <summary>Largest design document the adapter will parse.</summary>
    public const int MaxDocumentChars = 200_000;

    [JSExport]
    public static string Examples() => Run(() => new
    {
        examples = CircuitExamples.All(),
        reference = CircuitCompiler.Reference.Select(r => new { mnemonic = r.Mnemonic, operands = r.Operands, meaning = r.Meaning }),
        limits = new { maxNodes = CircuitSession.MaxNodes, maxProgramBytes = CircuitCompiler.MaxProgramBytes, instructionBudget = CircuitSession.InstructionBudget, maxQueue = CircuitSession.MaxQueue },
    });

    [JSExport]
    public static string Apply(string designJson, bool fresh) => Run(() =>
    {
        if (designJson.Length > MaxDocumentChars) return new { build = new BuildResult(false, null, 0, [new(null, null, "The design is too large.")], "too-large"), snapshot = session.Snapshot() };
        var design = JsonSerializer.Deserialize<CircuitDesign>(designJson, Json) ?? throw new JsonException("Empty design.");
        return new { build = session.Apply(design, fresh), snapshot = session.Snapshot() };
    });

    [JSExport] public static string Reset() => Run(() => new { build = session.Reset(), snapshot = session.Snapshot() });

    [JSExport]
    public static string Send(int value) => Run(() =>
    {
        var (ok, code, message, events) = session.Send(value);
        return new { sent = ok, code, message, events, snapshot = session.Snapshot() };
    });

    [JSExport]
    public static string Step() => Run(() =>
    {
        var (ok, code, message, events) = session.Step();
        return new { stepped = ok, code, message, events, snapshot = session.Snapshot() };
    });

    [JSExport]
    public static string SetInput(string nodeId) => Run(() =>
    {
        var (ok, code, message) = session.SetInput(nodeId);
        return new { set = ok, code, message, snapshot = session.Snapshot() };
    });

    [JSExport] public static string Snapshot() => Run(() => new { snapshot = session.Snapshot() });
    [JSExport] public static string Trace(int activationId) => Run(() => new { trace = session.Trace(activationId) });
    [JSExport] public static string Memory(string nodeId) => Run(() => new { memory = session.Memory(nodeId) });

    private static string Run(Func<object> action)
    {
        try
        {
            var result = action();
            var payload = JsonSerializer.SerializeToNode(result, result.GetType(), Json)!.AsObject();
            payload["ok"] = true;
            return payload.ToJsonString(Json);
        }
        catch (JsonException error)
        {
            return JsonSerializer.Serialize(new { ok = false, code = "bad-json", message = $"The design could not be read: {error.Message}" }, Json);
        }
        catch (Exception error)
        {
            return JsonSerializer.Serialize(new { ok = false, code = "runtime", message = error.Message }, Json);
        }
    }
}
