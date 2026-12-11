using Anam.Engine;

namespace Anam.Experiments;

/// <summary>Complete development-only A–F resource workload; probe results never influence training.</summary>
public sealed class Experiment008C1BCase(string condition, int history, int auditLimit, Experiment008C1BTrace trace)
{
    private readonly string _representation = condition == "SHUFFLED" ? "SC" : condition;
    private readonly Experiment008C1BWork _work = new(auditLimit);
    private readonly List<object> _observations = [];
    private int _opportunities;
    private int _probes;
    private string _stage = "initial";
    private string _operation = "initial";
    private NeuralMachine _live = null!;
    private Dictionary<int, byte[]> _initialPrograms = null!;
    private SynapseStateSnapshot[] _initialSynapses = null!;
    private void ChargeRoot(NeuralMachine m, string category)
    {
        trace.Write(new { kind = "initial", condition, history, category, snapshot = m.CaptureProtocolSnapshot(), local = m.ReadLocalPlasticityState(), audit = m.ReadAudit() });
        _work.Add(category, m.GetStatistics(), m.GetStatistics(), m.ReadAudit().Count);
    }
    private void Train(NeuralMachine m, string stage, int index, string category, bool swap = false)
    {
        _operation = category;
        var before = m.GetStatistics(); int offset = m.ReadAudit().Count;
        long start = m.CurrentTick;
        int context = stage == "A" ? 1 : stage == "C" ? 1 + index / 2 % 2 : 2;
        int cue = (index + (history == 1 ? 1 : 0)) % 2;
        // Development relations are uniform within a context/pass, not confirmatory crossed targets.
        bool outcome = history == 3 || (index / 4 + (stage == "E" ? 1 : 0)) % 2 == 0;
        if (stage == "removed-outcome") outcome = false;
        int phase = history == 2 ? index % 4 : 0;
        int gap = history == 2 ? new[] { 3, 7, 11, 3 }[index % 4] : 3;
        long contextTick = start + 1 + phase, cueTick = contextTick + gap;
        var events = new List<(long Tick, int Port, byte Value)> { (contextTick, 6, (byte)context), (cueTick, swap ? 1 - cue : cue, 3) };
        if (outcome) events.Add((condition == "SHUFFLED" ? start + 32 + phase : cueTick + 4, 2, 1));
        if (history == 3) events.Add((start + 2, 7, 9));
        Experiment008CNetwork.Advance(m, start + 40, events.OrderBy(x => x.Tick).ToArray());
        var audit = m.ReadAudit().Skip(offset).ToArray();
        trace.Write(new { kind = "training", condition, history, stage, index, category, inputs = events.Select(e => new { e.Tick, e.Port, e.Value }), snapshot = m.CaptureProtocolSnapshot(), local = m.ReadLocalPlasticityState(), audit });
        _work.Add(category, before, m.GetStatistics(), audit.Length);
        if (m.GetStatistics().Faults != 0) throw new InvalidOperationException("Training fault.");
    }
    private void Probe(NeuralMachine source, string category, string intervention, int context, int cue, int phase = 0, int gap = 3, int reveal = 4)
    {
        _operation = category + "/" + intervention;
        string unchanged = Experiment008C1BDiagnostics.Fingerprint(source);
        var clone = Experiment008CNetwork.ProbeClone(source, _representation);
        if (intervention == "program") clone = clone.CreateLocalIntervention(programs: _initialPrograms);
        if (intervention == "config" && _representation == "DATA") clone = clone.CreateLocalIntervention(clearState: true);
        if (intervention == "synapse") clone = clone.CreateLocalIntervention(synapses: _initialSynapses);
        if (intervention == "cut-output") clone = clone.CreateLocalIntervention(cutSource: 3 + cue);
        if (intervention == "cut-context") clone = clone.CreateLocalIntervention(cutSource: 6);
        if (intervention == "cut-cue") clone = clone.CreateLocalIntervention(cutSource: cue);
        if (intervention == "remove-owner") clone = clone.CreateLocalIntervention(removeNeuron: 3 + cue);
        if (intervention == "snapshot") clone = clone.CaptureCheckpoint().Restore();
        int physicalCue = intervention == "physical-swap" ? 1 - cue : cue;
        var result = Experiment008C1BDiagnostics.Run(clone, intervention == "missing-context" ? -1 : context,
            intervention == "missing-cue" ? -1 : physicalCue, phase, gap, reveal, category,
            $"{condition}/{history}/{_stage}/{intervention}", _work, trace, distractor: intervention == "distractor", reordered: intervention == "reordered");
        _observations.Add(result); _probes++;
        if (unchanged != Experiment008C1BDiagnostics.Fingerprint(source)) throw new InvalidOperationException("Diagnostic clone leaked into source.");
    }
    private void Grid(NeuralMachine source, string category, string intervention)
    {
        foreach (int context in new[] { 1, 2 }) foreach (int cue in new[] { 0, 1 }) Probe(source, category, intervention, context, cue);
    }
    /// <summary>Runs the entire fixed workload or preserves its explicit blocking condition.</summary>
    public object Run()
    {
        _live = Experiment008CNetwork.Create(_representation);
        _initialPrograms = new[] { 3, 4 }.ToDictionary(id => id, id => _live.ReadProgram(id));
        _initialSynapses = _live.CaptureSnapshot().Synapses;
        string status = "PASS"; string? error = null;
        try
        {
            ChargeRoot(_live, "live");
            foreach (string stage in new[] { "A", "B", "C", "E", "F" })
            {
                _stage = stage;
                for (int i = 0; i < 8; i++)
                {
                    Train(_live, stage, i, "live"); _opportunities++;
                    if (i is 1 or 3 or 5) Grid(_live, "trajectory", "none");
                }
                Grid(_live, "endpoint", "none");
                if (stage is "B" or "E")
                    foreach (string intervention in new[] { "program", "config", "synapse", "cut-output", "cut-context", "cut-cue", "remove-owner", "snapshot", "missing-context", "missing-cue" }) Grid(_live, "causal", intervention);
                if (stage == "C")
                {
                    _stage = "D"; var before = _live.GetStatistics(); int offset = _live.ReadAudit().Count;
                    Experiment008CNetwork.Advance(_live, _live.CurrentTick + 32);
                    trace.Write(new { kind = "retention", condition, history, snapshot = _live.CaptureProtocolSnapshot(), audit = _live.ReadAudit().Skip(offset).ToArray() });
                    _work.Add("live", before, _live.GetStatistics(), _live.ReadAudit().Count - offset);
                    Grid(_live, "endpoint", "none"); Robustness();
                }
                if (stage == "E") Robustness();
            }
            _stage = "F-diagnostics";
            Grid(_live, "robustness", "physical-swap"); Grid(_live, "robustness", "reordered");
            // Identity labels have no wire representation: a semantic rename leaves these same physical inputs unchanged.
            Grid(_live, "robustness", "identifier-rename");
            var recovery = Experiment008CNetwork.ProbeClone(_live, _representation);
            var fresh = Experiment008CNetwork.Create(_representation); ChargeRoot(fresh, "causal");
            string retained = Experiment008C1BDiagnostics.Fingerprint(_live);
            for (int i = 0; i < 8; i++) { Train(recovery, "F", i, "causal"); Train(fresh, "F", i, "causal"); }
            Grid(recovery, "causal", "recovery-retained"); Grid(fresh, "causal", "recovery-fresh");
            var swapped = Experiment008CNetwork.ProbeClone(_live, _representation);
            for (int i = 0; i < 8; i++) Train(swapped, "F", i, "robustness", swap: true);
            Grid(swapped, "robustness", "physical-swap");
            var removed = Experiment008CNetwork.Create(_representation); ChargeRoot(removed, "causal");
            for (int i = 0; i < 8; i++) Train(removed, "removed-outcome", i, "causal");
            Grid(removed, "causal", "removed-outcome");
            if (retained != Experiment008C1BDiagnostics.Fingerprint(_live)) throw new InvalidOperationException("Diagnostic training leaked.");
        }
        catch (Exception e) { status = "BLOCKED"; error = e.Message; }
        // The case-end evidence record is explicitly charged as well, including on failed cases.
        try { _work.Add("endpoint", _live.GetStatistics(), _live.GetStatistics(), 0); } catch (InvalidOperationException e) { status = "BLOCKED"; error = e.Message; }
        trace.Write(new { kind = "case-end", condition, history, status, stage = _stage, operation = _operation, total = _work.Total, categories = _work.Categories, error });
        return new { condition, history, status, stage = _stage, operation = _operation, opportunities = _opportunities, probes = _probes,
            total = _work.Total, categories = _work.Categories, auditLimit = _work.AuditLimit, observations = _observations, error };
    }
    private void Robustness()
    {
        foreach (int phase in Enumerable.Range(0, 4)) foreach (int gap in new[] { 3, 7, 11 })
            foreach (int context in new[] { 1, 2 }) foreach (int cue in new[] { 0, 1 })
                Probe(_live, "robustness", "distractor", context, cue, phase, gap);
    }
}
