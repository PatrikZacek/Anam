using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Serialization;
using Anam.Playground;
using Anam.Playground.Circuits;
using Anam.Playground.Cookies;
using Anam.Playground.Drawing;
using Anam.Playground.Motion.Feedback;
using Anam.Playground.Motion.Joints;
using Anam.Playground.Motion.Signs;
using Anam.Playground.Motion.SixMoves;
using Anam.Playground.Study;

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

    [JSExport]
    public static string Examples() => Run(() => new
    {
        examples = CircuitExamples.All(),
        reference = CircuitCompiler.Reference.Select(r => new { mnemonic = r.Mnemonic, operands = r.Operands, meaning = r.Meaning }),
        limits = new { maxNodes = CircuitSession.MaxNodes, maxProgramBytes = CircuitCompiler.MaxProgramBytes, instructionBudget = CircuitSession.InstructionBudget, maxQueue = CircuitSession.MaxQueue, maxDocumentBytes = CircuitJson.MaxDocumentBytes },
    });

    [JSExport]
    public static string Apply(string designJson, bool fresh) => Run(() =>
    {
        if (designJson.Length > CircuitJson.MaxDocumentChars) return new { build = new BuildResult(false, null, 0, [new(null, null, "The design is too large.")], "too-large"), snapshot = session.Snapshot() };
        var design = Draft(designJson);
        return new { build = session.Apply(design, fresh), snapshot = session.Snapshot() };
    });

    /// <summary>The page's working design. Parsed with the same strict rules as a saved file.</summary>
    private static CircuitDesign Draft(string json) =>
        json.Length > CircuitJson.MaxDocumentChars ? throw new JsonException("The design is too large.")
        : JsonSerializer.Deserialize<CircuitDesign>(json, CircuitJson.Options) ?? throw new JsonException("Empty design.");

    /// <summary>Import step 1: parse and validate a file without touching the machine. Never builds or runs it.</summary>
    [JSExport]
    public static string ReadDocument(string text) => Run(() =>
    {
        var errors = new List<BuildError>();
        var design = CircuitJson.Parse(text, errors);
        return new { valid = design is not null, errors, design };
    });

    /// <summary>Export: the canonical saved text of the working design, and whether it builds as it is.</summary>
    [JSExport]
    public static string Export(string designJson) => Run(() =>
    {
        var saved = CircuitJson.Save(Draft(designJson));
        return new { document = saved.Document, refusal = saved.Refusal, errors = saved.Errors };
    });

    /// <summary>Rename, move, change the watched cell: copied onto the running revision without touching the machine.</summary>
    [JSExport]
    public static string Present(string designJson) => Run(() =>
    {
        var (ok, code, message) = session.UpdatePresentation(Draft(designJson));
        return new { presented = ok, code, message, snapshot = session.Snapshot() };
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

/// <summary>
/// Thin JavaScript adapter over <see cref="StudySession"/> for Rerun the Study. Same JSON envelope as the others.
/// The page fetches the registered plans and archived runs as text; C# checks their hashes before running anything.
/// </summary>
[SupportedOSPlatform("browser")]
public static partial class StudyExports
{
    private static readonly StudySession session = new();

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    [JSExport]
    public static string LoadConfirmation(string plan, string histories) => Run(() =>
    {
        session.LoadConfirmation(plan, histories);
        return new { histories = session.Histories(StudySession.Confirmation).Select(h => new { h.Id, h.Axis, h.Mismatch }) };
    });

    [JSExport]
    public static string LoadDevelopment(string plan, string histories) => Run(() =>
    {
        session.LoadDevelopment(plan, histories);
        return new { histories = session.Histories(StudySession.Development).Select(h => new { h.Id, h.Axis, h.Mismatch }) };
    });

    [JSExport] public static string Step(string panel) => Run(() => new { progress = session.Step(panel) });
    [JSExport] public static string Progress(string panel) => Run(() => new { progress = session.Progress(panel) });
    [JSExport] public static string ResetPanel(string panel) => Run(() => { session.ResetPanel(panel); return new { progress = session.Progress(panel) }; });
    [JSExport] public static string Detail(string panel, int position) => Run(() => new { detail = session.Detail(panel, position) });
    [JSExport] public static string Fresh(string seed, int axis, bool mismatch) => Run(() => new { detail = session.Fresh(seed, axis, mismatch) });
    [JSExport] public static string Trace(string run, int task, int position) => Run(() => new { trace = session.Trace(run, task, position) });

    /// <summary>The decoded programs of the experienced learner (A and B) and the fixed rule (C).</summary>
    [JSExport]
    public static string Programs() => Run(() => new
    {
        adaptive = StudySession.Program("adaptive", 4),
        symmetric = StudySession.Program("symmetric", 12),
    });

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
/// Thin JavaScript adapter over <see cref="CookieSession"/> for Pip's Cookie Orders. Every call returns JSON:
/// { "ok": true, ... } or { "ok": false, "code": "...", "message": "..." }.
/// </summary>
[SupportedOSPlatform("browser")]
public static partial class CookieExports
{
    private static CookieSession session = new();

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    [JSExport] public static string State() => Run(() => new { view = session.View(), listing = CookieSession.Listing(Convert.ToHexString(CookieProgram.Factory)), fixture = CookieProgram.FixtureId });
    [JSExport] public static string NewLesson(int addToken) => Run(() => { session = new CookieSession(addToken); return new { view = session.View() }; });
    [JSExport] public static string Give(string verb, int quantity, int tray) => Run(() => new { view = session.Give(verb, quantity, tray) });
    [JSExport] public static string Verdict(int order, int attempt, bool right) => Run(() => new { view = session.Verdict(order, attempt, right) });
    [JSExport] public static string SetAside() => Run(() => new { view = session.SetAside() });
    [JSExport] public static string StartService() => Run(() => new { view = session.StartService() });
    [JSExport] public static string ServeNext() => Run(() => new { view = session.ServeNext() });
    [JSExport] public static string EndService() => Run(() => new { view = session.EndService() });
    [JSExport] public static string NewDay() => Run(() => new { view = session.NewDay() });
    [JSExport] public static string SaveBook() => Run(() => new { book = session.SaveBook() });
    [JSExport] public static string OpenBook(string json) => Run(() => { session = CookieSession.OpenBook(json); return new { view = session.View() }; });
    [JSExport] public static string Inspect(int activation) => Run(() => new { activation = session.Inspect(activation) });
    [JSExport] public static string Listing(string hex) => Run(() => new { lines = CookieSession.Listing(hex) });
    [JSExport] public static string Experiment(string name) => Run(() => new { result = CookieLab.Run(session, name) });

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
        catch (CookieFaultException fault)
        {
            return JsonSerializer.Serialize(new { ok = false, code = "fault", message = fault.Message }, Json);
        }
        catch (Exception error)
        {
            return JsonSerializer.Serialize(new { ok = false, code = "runtime", message = error.Message }, Json);
        }
    }
}

/// <summary>
/// Teach Anam to Draw: a picture shown once, judged with one shared verdict, on a network of eyes, controllers and
/// motors. The page owns the draft drawing; the network only ever receives a submitted picture or a verdict.
/// </summary>
[SupportedOSPlatform("browser")]
public static partial class DrawingExports
{
    private static DrawingSession session = new();
    private static DrawingBenchmark? bench;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    [JSExport] public static string State() => Run(() => new { view = session.View(), listing = DrawingProgram.ControllerListing(), heart = DrawingProgram.Heart, smile = DrawingProgram.Smile });
    [JSExport] public static string Fresh(int side, bool sight) => Run(() => { session = new DrawingSession(side, sight); return new { view = session.View() }; });
    [JSExport] public static string Show(string picture, string name) => Run(() => new { view = session.Show(picture, name) });
    [JSExport] public static string Verdict(int attempt, bool right) => Run(() => new { view = session.Verdict(attempt, right) });
    [JSExport] public static string Follow(string run, int round, int a, int b) => Run(() => new { follow = session.Follow(run, round, a, b) });
    [JSExport] public static string Inspect(string run, int round, int cell) => Run(() => new { inspect = session.Inspect(run, round, cell) });
    [JSExport] public static string Compare(string mode) => Run(() => new { comparison = session.Compare(mode) });
    [JSExport] public static string Scale(string picture, int side) => Run(() => new { picture = DrawingProgram.Scale(picture, side) });

    // The opt-in benchmark runs in small steps so the page can cancel between them.
    [JSExport] public static string BenchStart(int side, string device) => Run(() => { bench = new DrawingBenchmark(side, device); return new { started = true }; });
    [JSExport] public static string BenchEpisode(int seed, bool warmup) => Run(() => new { sample = (bench ?? throw new PlaygroundRuleException("no-bench", "Start the benchmark first.")).Episode((uint)seed, warmup) });
    [JSExport] public static string BenchRedraws(int count, bool warmup) => Run(() => new { samples = (bench ?? throw new PlaygroundRuleException("no-bench", "Start the benchmark first.")).Redraws(count, warmup).Count });
    [JSExport] public static string BenchReport() => Run(() => new { report = (bench ?? throw new PlaygroundRuleException("no-bench", "Start the benchmark first.")).Report() });
    [JSExport] public static string BenchCancel() => Run(() => { bench = null; return new { cancelled = true }; });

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
        catch (DrawingFaultException fault)
        {
            return JsonSerializer.Serialize(new { ok = false, code = "fault", message = fault.Message }, Json);
        }
        catch (Exception error)
        {
            return JsonSerializer.Serialize(new { ok = false, code = "runtime", message = error.Message }, Json);
        }
    }
}

/// <summary>Motion Lab: recorded ANAM-037 to 040 machines answer requests, and their training runs live in short batches.</summary>
[SupportedOSPlatform("browser")]
public static partial class MotionExports
{
    private static readonly SixMovesSession six = new();
    private static readonly SignsSession signs = new();
    private static readonly FeedbackSession feedback = new();
    private static readonly JointsSession joints = new();

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    [JSExport] public static string SixOpen(string id, string file) => Run(() => new { start = six.Open(id, file) });
    [JSExport] public static string SixProbe(int stage, int move, bool bypass) => Run(() => new { probe = six.Probe(stage, move, bypass) });
    [JSExport] public static string SixTrainStart() => Run(() => new { training = six.StartTraining() });
    [JSExport] public static string SixTrain(int milliseconds) => Run(() => new { training = six.Train(milliseconds) });
    [JSExport] public static string SixTrainStop() => Run(() => { six.StopTraining(); return new { stopped = true }; });

    [JSExport] public static string SignsOpen(string id, string file) => Run(() => new { start = signs.Open(id, file) });
    [JSExport] public static string SignsAsk(int cue, bool switched, bool practiced) => Run(() => new { probe = signs.Ask(cue, switched, practiced) });
    [JSExport] public static string SignsDirect(int plan, bool practiced) => Run(() => new { probe = signs.Direct(plan, practiced) });
    [JSExport] public static string SignsPracticeStart() => Run(() => new { practice = signs.StartPractice() });
    [JSExport] public static string SignsPractice(int milliseconds) => Run(() => new { practice = signs.Practice(milliseconds) });
    [JSExport] public static string SignsPracticeStop() => Run(() => { signs.StopPractice(); return new { stopped = true }; });

    [JSExport] public static string FeedbackOpen(string id, string file) => Run(() => new { start = feedback.Open(id, file) });
    [JSExport] public static string FeedbackStart() => Run(() => new { round = feedback.StartVerdicts() });
    [JSExport] public static string FeedbackReport(bool success) => Run(() => new { answer = feedback.Report(success) });
    [JSExport] public static string FeedbackNext(int cue, bool switched) => Run(() => new { round = feedback.Next(cue, switched) });

    [JSExport] public static string JointsOpen() => Run(() => new { start = joints.Open() });
    [JSExport] public static string JointsJudge() => Run(() => new { attempt = joints.StartJudging() });
    [JSExport] public static string JointsReport(bool good) => Run(() => new { answer = joints.Report(good) });
    [JSExport] public static string JointsNext(int target) => Run(() => new { attempt = joints.Next(target) });
    [JSExport] public static string JointsPracticeStart(string start, string other) => Run(() => new { practice = joints.StartPractice(start, other) });
    [JSExport] public static string JointsPractice(int milliseconds) => Run(() => new { practice = joints.Practice(milliseconds) });
    [JSExport] public static string JointsPracticeStop() => Run(() => { joints.StopPractice(); return new { stopped = true }; });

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
