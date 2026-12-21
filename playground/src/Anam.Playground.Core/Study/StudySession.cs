using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Anam.Engine;
using Anam.L2L;

namespace Anam.Playground.Study;

/// <summary>One arm's scores on the target tasks of one history, read from the study's own summary line.</summary>
public sealed record ArmResult(string Arm, string Branch, string Mode, bool RetainRegulator, int InitialRegulator,
    int Errors, int N, int[] TaskErrors, int[] PositionErrors);

/// <summary>
/// One history as the frozen <see cref="HistoryRunner"/> computed it. <see cref="MatchesArchive"/> is null for a
/// visitor's own seed, which has no archived line to compare with.
/// </summary>
public sealed record HistoryResult(string Panel, int Index, string Id, string Seed, int Axis, bool Mismatch,
    bool? MatchesArchive, int AcquiredRegulator, ArmResult[] Arms, long Instructions);

/// <summary>Running totals over the histories of a panel computed so far, in plan order.</summary>
public sealed record PanelProgress(string Panel, int Completed, int Total, int Matching, ArmTotals[] Arms,
    HistoryResult? Last, string? Sha256, bool? Reproduced);

public sealed record ArmTotals(string Arm, int Errors, int N, int[] PositionErrors, int[] ErrorsByAxis, int[] NByAxis);

/// <summary>One card of one task, as the runner's trace recorded it before and after the observation.</summary>
public sealed record StudyCard(int Position, int Cue, int Prediction, int Outcome, bool Flipped, bool Correct,
    int RegulatorBefore, int RegulatorAfter, int[] Votes, int[] Forecasts, int ColorScore, int ShapeScore, string Basis);

public sealed record StudyTask(string Phase, int Task, int Axis, int Polarity, StudyCard[] Cards);

/// <summary>A learner's run through a phase: the source tasks of a configuration, or the target tasks of an arm.</summary>
public sealed record StudyRun(string Key, string Arm, string Configuration, string? Branch, string Mode,
    StudyTask[] Tasks);

public sealed record Divergence(int Task, int Position, int PredictionA, int PredictionB);

public sealed record HistoryDetail(HistoryResult Result, StudyRun[] Sources, StudyRun[] Targets, Divergence? FirstDivergence);

/// <summary>
/// Reruns ANAM-L2L-01 histories with the study's own plan types, task generator and history runner, all linked
/// unchanged from <c>research/learning-to-learn-v1</c>. Plans and archived summaries are passed in as text and
/// checked against the hashes the study recorded before anything runs.
/// </summary>
public sealed class StudySession
{
    public const string Confirmation = "confirmation";
    public const string Development = "development";

    /// <summary>SHA-256 of <c>plans/confirmation-v1.json</c>, as recorded in <c>runs/confirmation-main/manifest.json</c>.</summary>
    public const string ConfirmationPlanSha256 = "58eba13af095bfcf855ee7db112d50fa688ee6198763197b1909c0b18a1db332";
    /// <summary>SHA-256 of <c>runs/confirmation-main/histories.jsonl</c>, the archived primary run.</summary>
    public const string ConfirmationHistoriesSha256 = "a06b54bda5a850ba73548f71daa30152eda6ff85c6e480e06aa707f17a30ece1";
    /// <summary>SHA-256 of <c>plans/round1.json</c>, as recorded in <c>runs/round1/manifest.json</c>.</summary>
    public const string DevelopmentPlanSha256 = "b15808ce6311835d61d59d28e0c20ce40714e5b7fdaa885211ec5d7f36e9aade";
    /// <summary>SHA-256 of <c>runs/round1/histories.jsonl</c>, the archived development round.</summary>
    public const string DevelopmentHistoriesSha256 = "6284b0d038790410d74ec97d6b52fc0bd2b6537ea0bde340ee0213fbda496c21";

    private sealed record Panel(string Name, StudyPlan Plan, string[] Archive, int[] Order, (string Arm, string Branch)[] Arms);

    private readonly Dictionary<string, Panel> panels = new(StringComparer.Ordinal);
    private readonly Dictionary<string, PanelRun> runs = new(StringComparer.Ordinal);
    private (string Key, EvidenceWriter Writer, StudyPlan Plan)? detail;

    /// <summary>Loads the confirmation panel. Throws unless both files are exactly the archived ones.</summary>
    public void LoadConfirmation(string planText, string historiesText)
    {
        var plan = LoadPlan(planText, ConfirmationPlanSha256);
        var archive = LoadArchive(historiesText, ConfirmationHistoriesSha256, plan.Histories.Length);
        panels[Confirmation] = new(Confirmation, plan, archive, Enumerable.Range(0, plan.Histories.Length).ToArray(),
            [("A", "A"), ("B", "B"), ("C", "C")]);
        runs.Remove(Confirmation);
    }

    /// <summary>
    /// Loads the development round's plan and archived summaries. Only its mismatched histories are run, but each
    /// runs every development configuration so its line can be compared with the archive as a whole.
    /// </summary>
    public void LoadDevelopment(string planText, string historiesText)
    {
        var plan = LoadPlan(planText, DevelopmentPlanSha256);
        var archive = LoadArchive(historiesText, DevelopmentHistoriesSha256, plan.Histories.Length);
        int[] order = plan.Histories.Select((h, i) => (h, i)).Where(p => p.h.Mismatch).Select(p => p.i).ToArray();
        panels[Development] = new(Development, plan, archive, order,
            [("A", "adapt4"), ("B", "adapt4-reset"), ("C", "pooled")]);
        runs.Remove(Development);
    }

    public bool Loaded(string panel) => panels.ContainsKey(panel);

    public IReadOnlyList<(string Id, int Axis, bool Mismatch)> Histories(string panel)
    {
        var p = Get(panel);
        return p.Order.Select(i => (p.Plan.Histories[i].Id, p.Plan.Histories[i].Axis, p.Plan.Histories[i].Mismatch)).ToArray();
    }

    /// <summary>Runs the next history of a panel in plan order and adds it to the panel's totals.</summary>
    public PanelProgress Step(string panel)
    {
        var p = Get(panel);
        if (!runs.TryGetValue(panel, out var run)) runs[panel] = run = new PanelRun(p);
        if (run.Completed < p.Order.Length)
        {
            int index = p.Order[run.Completed];
            var (result, line) = Run(p, index, new EvidenceWriter(false));
            run.Add(result, line);
        }
        return run.Progress();
    }

    public PanelProgress Progress(string panel) =>
        runs.TryGetValue(panel, out var run) ? run.Progress() : new PanelRun(Get(panel)).Progress();

    public void ResetPanel(string panel) { Get(panel); runs.Remove(panel); }

    /// <summary>Runs one archived history with its trace captured, so each card and decision can be shown.</summary>
    public HistoryDetail Detail(string panel, int position)
    {
        var p = Get(panel);
        if ((uint)position >= p.Order.Length) throw new PlaygroundRuleException("bad-history", "There is no such history.");
        var writer = new EvidenceWriter(true);
        var (result, _) = Run(p, p.Order[position], writer);
        detail = ($"{panel}/{position}", writer, p.Plan);
        return BuildDetail(result, writer, p.Plan, p.Arms);
    }

    /// <summary>
    /// Runs the confirmation plan's configurations on a history the study never generated. Nothing to compare
    /// with: the result is exploratory.
    /// </summary>
    public HistoryDetail Fresh(string seed, int axis, bool mismatch)
    {
        var p = Get(Confirmation);
        seed = (seed ?? "").Trim();
        if (seed.Length is 0 or > 128 || seed.Any(char.IsControl))
            throw new PlaygroundRuleException("bad-seed", "A seed is 1 to 128 printable characters.");
        if (axis is not (0 or 1)) throw new PlaygroundRuleException("bad-axis", "The predictive feature is 0 (color) or 1 (shape).");
        var history = new HistoryPlan("visitor", seed, axis, mismatch);
        var writer = new EvidenceWriter(true);
        var summary = new HistoryRunner(p.Plan, history, writer).Run();
        var result = Summarize(Fresh: true, "visitor", -1, history, Serialize(summary), null, p.Arms);
        detail = ("visitor", writer, p.Plan);
        return BuildDetail(result, writer, p.Plan, p.Arms);
    }

    /// <summary>
    /// Replays one card's decision from the last detailed history, instruction by instruction, from the VM audit
    /// the learner recorded while the runner played it.
    /// </summary>
    public ActivationTrace Trace(string runKey, int task, int position)
    {
        var (_, writer, plan) = detail ?? throw new PlaygroundRuleException("no-detail", "Open a history first.");
        var parts = runKey.Split('/');
        if (parts.Length != 3) throw new PlaygroundRuleException("bad-run", "Unknown learner.");
        string config = parts[0], phase = parts[2];
        string? branch = parts[1] == "-" ? null : parts[1];
        var configuration = plan.Configurations.FirstOrDefault(c => c.Id == config)
            ?? throw new PlaygroundRuleException("bad-run", "Unknown learner.");
        if (!writer.AuditByTask.TryGetValue(EvidenceWriter.TaskKey(config, branch, phase, task), out var rows))
            throw new PlaygroundRuleException("bad-run", "No recording for that task.");

        // Each card is two activations of the owner neuron: the cue, then the observed outcome.
        int seen = -1, begin = -1;
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (r.Origin != "VM" || r.Actor != OwnerNeuron || r.Operation != "local-before") continue;
            if (++seen == 2 * position) { begin = i; break; }
        }
        if (begin < 0) throw new PlaygroundRuleException("bad-card", "No recording for that card.");
        var decoder = new ProgramDecoder(FeatureProgram.Get(configuration.Mode, configuration.Bound));
        var trace = TraceBuilder.Build(decoder, Glossary(configuration.Mode), "answer", OwnerNeuron, rows.Skip(begin).ToArray());
        if (!trace.Verified || trace.Input is < 0 or > 3)
            throw new InvalidOperationException("The instruction replay does not reproduce the machine's RAM.");
        return trace;
    }

    public static IReadOnlyList<ProgramLine> Program(string mode, int bound) =>
        new ProgramDecoder(FeatureProgram.Get(mode, bound)).Lines;

    private const int OwnerNeuron = 0;

    private static readonly Dictionary<int, string> Cells = new()
    {
        [0] = "preference", [1] = "color votes", [2] = "shape votes",
        [7] = "color forecast", [8] = "shape forecast", [9] = "last card",
        [10] = "waiting flag", [11] = "color bit", [12] = "shape bit",
    };

    private static TraceGlossary Glossary(string mode) => new(
        a => a == 0 && mode != "adaptive" ? null : Cells.TryGetValue(a, out var n) ? n : null,
        v => v is >= 0 and < 4 ? $"incoming card: {Cards.Names[v].ToLowerInvariant()}" : $"observed answer: {Cards.Action(v - 4)}",
        v => $"send to the output neuron: {(v == 0 ? "Stand" : v == 1 ? "Sit" : "?")}");

    private Panel Get(string panel) => panels.TryGetValue(panel ?? "", out var p) ? p
        : throw new PlaygroundRuleException("not-loaded", "That panel has not been loaded.");

    private static StudyPlan LoadPlan(string text, string sha256)
    {
        var bytes = Encoding.UTF8.GetBytes(text ?? "");
        if (Hex(SHA256.HashData(bytes)) != sha256)
            throw new PlaygroundRuleException("bad-plan", "The study plan is not the registered file.");
        var plan = JsonSerializer.Deserialize<StudyPlan>(bytes, StudyPlan.Json)
            ?? throw new PlaygroundRuleException("bad-plan", "The study plan is empty.");
        plan.Validate();
        return plan;
    }

    private static string[] LoadArchive(string text, string sha256, int count)
    {
        if (Hex(SHA256.HashData(Encoding.UTF8.GetBytes(text ?? ""))) != sha256)
            throw new PlaygroundRuleException("bad-archive", "The archived run is not the recorded file.");
        var lines = text!.Split('\n');
        if (lines.Length != count + 1 || lines[^1].Length != 0)
            throw new PlaygroundRuleException("bad-archive", "The archived run has the wrong number of histories.");
        return lines[..^1];
    }

    private static string Hex(byte[] hash) => Convert.ToHexString(hash).ToLowerInvariant();

    private static string Serialize(object summary) => JsonSerializer.Serialize(summary, StudyPlan.Json);

    private static (HistoryResult Result, string Line) Run(Panel p, int index, EvidenceWriter writer)
    {
        var history = p.Plan.Histories[index];
        string line = Serialize(new HistoryRunner(p.Plan, history, writer).Run());
        return (Summarize(false, p.Name, index, history, line, p.Archive[index], p.Arms), line);
    }

    private static HistoryResult Summarize(bool Fresh, string panel, int index, HistoryPlan history, string line,
        string? archived, (string Arm, string Branch)[] arms)
    {
        using var doc = JsonDocument.Parse(line);
        var root = doc.RootElement;
        var branches = root.GetProperty("branches").EnumerateArray().ToDictionary(b => b.GetProperty("id").GetString()!);
        var results = arms.Select(a =>
        {
            var b = branches[a.Branch];
            return new ArmResult(a.Arm, a.Branch, b.GetProperty("mode").GetString()!, b.GetProperty("retainRegulator").GetBoolean(),
                b.GetProperty("initialRegulator").GetInt32(), b.GetProperty("errors").GetInt32(), b.GetProperty("n").GetInt32(),
                Ints(b.GetProperty("taskErrors")), Ints(b.GetProperty("positionErrors")));
        }).ToArray();
        string adaptive = branches[arms[0].Branch].GetProperty("configuration").GetString()!;
        int acquired = root.GetProperty("sources").EnumerateArray()
            .First(s => s.GetProperty("configuration").GetString() == adaptive).GetProperty("regulator").GetInt32();
        long instructions = root.GetProperty("work").GetProperty("instructions").GetInt64();
        return new HistoryResult(panel, index, history.Id, history.Seed, history.Axis, history.Mismatch,
            Fresh ? null : string.Equals(line, archived, StringComparison.Ordinal), acquired, results, instructions);
    }

    private static int[] Ints(JsonElement e) => e.EnumerateArray().Select(x => x.GetInt32()).ToArray();

    private static HistoryDetail BuildDetail(HistoryResult result, EvidenceWriter writer, StudyPlan plan,
        (string Arm, string Branch)[] arms)
    {
        // Only the configurations behind the three arms are shown. The development round runs eight more, whose
        // programs decide differently; their rows are skipped here (they still ran, and are in the compared line).
        var shown = plan.Configurations.Where(c => c.Branches.Any(b => arms.Any(a => a.Branch == b.Id)))
            .ToDictionary(c => c.Id, c => c.Mode, StringComparer.Ordinal);
        // Pair each prediction row with the observation row that closed it, per learner and task.
        var tasks = new Dictionary<string, (string Config, string? Branch, string Phase, int Task, List<StudyCard> Cards, int Axis, int Polarity)>(StringComparer.Ordinal);
        JsonElement? pending = null;
        foreach (var row in writer.Traces)
        {
            string type = row.GetProperty("type").GetString()!;
            var p = row.GetProperty("payload");
            if (type == "prediction") { pending = p; continue; }
            if (type != "observation") continue;
            var d = pending ?? throw new InvalidOperationException("An observation without its prediction.");
            pending = null;
            string config = p.GetProperty("config").GetString()!;
            if (!shown.ContainsKey(config)) continue;
            string? branch = p.GetProperty("branch").ValueKind == JsonValueKind.Null ? null : p.GetProperty("branch").GetString();
            string phase = p.GetProperty("phase").GetString()!;
            int task = p.GetProperty("task").GetInt32();
            int position = p.GetProperty("position").GetInt32();
            if (d.GetProperty("config").GetString() != config || d.GetProperty("position").GetInt32() != position)
                throw new InvalidOperationException("Prediction and observation rows are out of order.");
            string key = EvidenceWriter.TaskKey(config, branch, phase, task);
            if (!tasks.TryGetValue(key, out var t))
                tasks[key] = t = (config, branch, phase, task, [], p.GetProperty("axis").GetInt32(), p.GetProperty("polarity").GetInt32());

            var decision = d.GetProperty("decision");
            int cue = d.GetProperty("observation").GetInt32();
            int prediction = d.GetProperty("prediction").GetInt32();
            int outcome = p.GetProperty("observation").GetInt32();
            int reg = decision.GetProperty("regulator").GetInt32();
            int[] votes = Ints(decision.GetProperty("expertVotes"));
            int[] forecasts = Ints(decision.GetProperty("expertPredictions"));
            int colorScore = Math.Abs(votes[0]) + reg, shapeScore = Math.Abs(votes[1]);
            string basis = shapeScore > colorScore ? "shape" : "color";
            if (forecasts[basis == "shape" ? 1 : 0] != prediction)
                throw new InvalidOperationException("The decision explanation does not match the machine's output.");
            t.Cards.Add(new StudyCard(position, cue, prediction, outcome, p.GetProperty("flipped").GetBoolean(),
                prediction == outcome, reg, p.GetProperty("after").GetProperty("regulator").GetInt32(), votes, forecasts,
                colorScore, shapeScore, basis));
        }

        StudyRun Learner(string arm, string config, string? branch, string phase, string mode)
        {
            var list = tasks.Values.Where(t => t.Config == config && t.Branch == branch && t.Phase == phase)
                .OrderBy(t => t.Task).Select(t => new StudyTask(phase, t.Task, t.Axis, t.Polarity, t.Cards.ToArray())).ToArray();
            return new StudyRun($"{config}/{branch ?? "-"}/{phase}", arm, config, branch, mode, list);
        }

        var configs = tasks.Values.Where(t => t.Branch is not null).Select(t => (t.Config, Branch: t.Branch!)).Distinct().ToArray();
        string ConfigOf(string branch) => configs.First(c => c.Branch == branch).Config;
        var targets = result.Arms.Select(a => Learner(a.Arm, ConfigOf(a.Branch), a.Branch, "target", a.Mode)).ToArray();
        // A and B share one source run; C ran its own.
        var sources = targets.GroupBy(t => t.Configuration)
            .Select(g => Learner(string.Join("+", g.Select(t => t.Arm)), g.Key, null, "source", g.First().Mode)).ToArray();

        Divergence? first = null;
        var a = targets.First(t => t.Arm == "A");
        var b = targets.First(t => t.Arm == "B");
        for (int k = 0; k < a.Tasks.Length && first is null; k++)
            for (int i = 0; i < a.Tasks[k].Cards.Length; i++)
                if (a.Tasks[k].Cards[i].Prediction != b.Tasks[k].Cards[i].Prediction)
                {
                    first = new Divergence(k, i, a.Tasks[k].Cards[i].Prediction, b.Tasks[k].Cards[i].Prediction);
                    break;
                }
        return new HistoryDetail(result, sources, targets, first);
    }

    private sealed class PanelRun(Panel panel)
    {
        private readonly List<HistoryResult> results = [];
        private readonly StringBuilder lines = new();
        private bool allMatch = true;
        public int Completed => results.Count;

        public void Add(HistoryResult r, string line)
        {
            results.Add(r);
            lines.Append(line).Append('\n');
            allMatch &= r.MatchesArchive == true;
        }

        public PanelProgress Progress()
        {
            var arms = panel.Arms.Select(a =>
            {
                var mine = results.Select(r => (r.Axis, Arm: r.Arms.First(x => x.Arm == a.Arm))).ToArray();
                int[] pos = new int[8], byAxis = new int[2], nByAxis = new int[2];
                foreach (var (axis, arm) in mine)
                {
                    for (int i = 0; i < pos.Length && i < arm.PositionErrors.Length; i++) pos[i] += arm.PositionErrors[i];
                    byAxis[axis] += arm.Errors;
                    nByAxis[axis] += arm.N;
                }
                return new ArmTotals(a.Arm, mine.Sum(m => m.Arm.Errors), mine.Sum(m => m.Arm.N), pos, byAxis, nByAxis);
            }).ToArray();
            bool complete = results.Count == panel.Order.Length;
            string? sha = null;
            bool? reproduced = null;
            if (complete && panel.Name == Confirmation)
            {
                sha = Hex(SHA256.HashData(Encoding.UTF8.GetBytes(lines.ToString())));
                reproduced = allMatch && sha == ConfirmationHistoriesSha256;
            }
            else if (complete) reproduced = allMatch;
            return new PanelProgress(panel.Name, results.Count, panel.Order.Length, results.Count(r => r.MatchesArchive == true),
                arms, results.LastOrDefault(), sha, reproduced);
        }
    }
}
