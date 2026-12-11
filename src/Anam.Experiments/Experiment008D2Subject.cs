using System.Security.Cryptography;
using System.Text.Json;
using Anam.Engine;

namespace Anam.Experiments;

/// <summary>Common event interface over unchanged evidence learners and independent FSM; assessment never enters this interface.</summary>
public sealed class Experiment008D2Subject
{
    private NeuralMachine? _vm;
    private Experiment008DFsm? _fsm;
    private readonly string _condition;
    private Experiment008D2Subject(string condition, bool blank) { _condition = condition; }
    /// <summary>Creates a fresh target-independent learner.</summary>
    public Experiment008D2Subject(string condition) : this(condition, true)
    { if (condition == "F") _fsm = new(); else _vm = Experiment008D2Profile.Create(condition); }
    /// <summary>Current logical tick.</summary>
    public long Tick => _vm?.CurrentTick ?? _fsm!.Tick;
    /// <summary>Full observable deterministic state.</summary>
    public object Snapshot() => _vm != null ? new { protocol = _vm.CaptureProtocolSnapshot(), local = _vm.ReadLocalPlasticityState() } : _fsm!.Snapshot();
    /// <summary>Read-only association evidence, never used to choose learner updates.</summary>
    public int[] Evidence() => _vm != null ? new[] { 1, 2 }.SelectMany(c => new[] { 0, 1 }.Select(q => Experiment008DNetwork.Evidence(_vm, _condition, c, q))).ToArray() : ReadFsmEvidence();
    private int[] ReadFsmEvidence() { var state = JsonSerializer.SerializeToElement(_fsm!.Snapshot()).GetProperty("state"); var bytes = state.EnumerateArray().Select(s => s.GetBytesFromBase64()).ToArray(); return new[] { 4, 5 }.SelectMany(a => new[] { 0, 1 }.Select(q => bytes[q][a] - 3)).ToArray(); }
    /// <summary>Append-only source fingerprint for detached diagnostics.</summary>
    public string Fingerprint() => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { state = Snapshot(), auditCount = _vm?.ReadAudit().Count ?? 0, last = _vm?.ReadAudit().LastOrDefault() })));
    /// <summary>Initialization audit, counted once for the actual fresh learner.</summary>
    public object[] InitialAudit() => _vm?.ReadAudit().Cast<object>().ToArray() ?? [];
    /// <summary>Current per-VM audit occupancy, including inherited clone evidence.</summary>
    public int AuditCount => _vm?.ReadAudit().Count ?? 0;
    /// <summary>Isolated quiescent clone; interventions operate only on the clone.</summary>
    public Experiment008D2Subject Clone(string intervention = "none")
    {
        var c = new Experiment008D2Subject(_condition, true);
        if (_fsm != null) { c._fsm = _fsm.Clone(true); c._fsm.Intervene(intervention, 0); return c; }
        c._vm = Experiment008DNetwork.Clone(_vm!, _condition);
        if (intervention == "program") c._vm = c._vm.CreateLocalIntervention(programs: new[] { 3, 4 }.ToDictionary(i => i, i => Experiment008DPrograms.Owner(_condition)));
        if (intervention == "config" && _condition == "D") c._vm = c._vm.CreateLocalIntervention(clearState: true, preservedMemoryAddresses: [7]);
        if (intervention == "snapshot") c._vm = c._vm.CaptureCheckpoint().Restore();
        return c;
    }
    /// <summary>Consumes only physical events and generic clocks, with all actual execution work returned.</summary>
    public Experiment008C2Step Advance(long end, Experiment008C2Event[] inputs)
    {
        if (_fsm != null) { long d = _fsm.Deliveries, w = _fsm.Transitions; var step = _fsm.Advance(end, inputs); return new(_fsm.Deliveries - d, _fsm.Transitions - w, step.Audit, step.Outputs); }
        var before = _vm!.GetStatistics(); int offset = _vm.ReadAudit().Count;
        try { Experiment008CNetwork.Advance(_vm, end, inputs.Select(e => (e.Tick, e.Port, e.Value)).ToArray()); }
        catch { throw; }
        var after = _vm.GetStatistics(); var audit = _vm.ReadAudit().Skip(offset).ToArray();
        if (after.Faults != before.Faults) throw new InvalidOperationException("Unexplained VM fault");
        return new(after.DeliveredSpikes - before.DeliveredSpikes, after.ExecutedInstructions - before.ExecutedInstructions, audit.Cast<object>().ToArray(), audit.Where(a => a.Operation == "activation" && a.Actor == 5 && a.Success).Select(a => a.Tick).ToArray());
    }
}
