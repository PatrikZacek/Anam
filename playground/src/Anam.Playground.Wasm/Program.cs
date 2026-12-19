using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Serialization;
using Anam.Playground;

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
