using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Anam.Engine;

namespace Anam.L2L;

/// <summary>
/// The playground's substitute for the study's <c>EvidenceWriter</c>, which lives in the study's
/// <c>Program.cs</c> beside its <c>Main</c> and writes gzip files. <see cref="HistoryRunner"/> is linked unchanged
/// and only ever calls <see cref="Trace"/> and <see cref="Audit"/>. Neither feeds back into the history summary it
/// returns, so counting rows instead of writing them cannot change a result.
/// <para>When <c>capture</c> is set (one history the visitor is looking at), the trace rows are kept as JSON in
/// the same serialization the study used, and the VM audit rows are kept per task, so the page can show each card
/// and replay any decision instruction by instruction.</para>
/// </summary>
internal sealed class EvidenceWriter(bool capture)
{
    public long TraceRows { get; private set; }
    public long AuditRows { get; private set; }
    public List<JsonElement> Traces { get; } = [];
    public Dictionary<string, List<MachineAuditEntry>> AuditByTask { get; } = new(StringComparer.Ordinal);

    public static string TaskKey(string config, string? branch, string phase, int task) =>
        $"{config}/{branch ?? "-"}/{phase}/{task}";

    public void Trace(object row)
    {
        TraceRows++;
        if (capture) Traces.Add(JsonSerializer.SerializeToElement(row, StudyPlan.Json));
    }

    public void Audit(object row)
    {
        AuditRows++;
        if (!capture) return;
        // The runner passes an anonymous { history, config, branch, phase, task, index, row }.
        var type = row.GetType();
        [UnconditionalSuppressMessage("Trimming", "IL2075",
            Justification = "The runner's anonymous row type lives in this assembly, which the WebAssembly build does not trim (TrimMode partial).")]
        object? Get(string name) => type.GetProperty(name)?.GetValue(row);
        string key = TaskKey((string)Get("config")!, (string?)Get("branch"), (string)Get("phase")!, (int)Get("task")!);
        if (!AuditByTask.TryGetValue(key, out var list)) AuditByTask[key] = list = [];
        list.Add((MachineAuditEntry)Get("row")!);
    }

    /// <summary>The study's writer also has this; the runner never calls it.</summary>
    public void History(object row) { }
}
