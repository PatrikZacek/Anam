using System.Text.Json;

namespace Anam.Experiments;

/// <summary>Complete bounded stochastic case, with private evaluation, continuous training and isolated diagnostics.</summary>
public sealed class Experiment008D3Case(int index, string condition, bool development, Experiment008C1BTrace trace)
{
    private readonly Experiment008D3Schedule _schedule = new(index, development);
    private readonly Experiment008D2Subject _live = new(condition);
    private readonly Dictionary<string, long[]> _costs = [];
    private readonly List<object> _observations = [];
    private readonly List<object> _episodes = [];
    private readonly List<object> _exceptions = [];
    private int _probes, _liveEpisodes, _exceptionEpisodes, _maxAudit;
    private long[] Total => Enumerable.Range(0, 5).Select(i => _costs.Values.Sum(c => c[i])).ToArray();
    private void Charge(string category, long deliveries, long work, long audit, long evaluator = 0)
    {
        if (!_costs.TryGetValue(category, out var row)) _costs[category] = row = new long[5];
        row[0] += deliveries; row[1] += work; row[2] += audit; row[3]++; row[4] += evaluator;
        var total = Total;
        if (total[0] > 8192 || total[1] > (condition == "F" ? 8192 : 2000000) || total[2] + total[3] > Experiment008D2Profile.AggregateCapacity) throw new InvalidOperationException("Whole-case resource admission exceeded");
    }
    private Experiment008C2Step Advance(Experiment008D2Subject subject, Experiment008C2Event[] inputs, long end, string category, object label)
    {
        var before = subject.Snapshot(); Experiment008C2Step step;
        try { step = subject.Advance(end, inputs); }
        catch { trace.Write(new { kind = "failed-advance", category, label, inputs, before, after = subject.Snapshot(), fullAudit = subject.InitialAudit() }); throw; }
        _maxAudit = Math.Max(_maxAudit, subject.AuditCount);
        trace.Write(new { kind = "advance", category, label, inputs, before, after = subject.Snapshot(), step.Deliveries, step.Work, audit = step.Audit, step.Outputs });
        Charge(category, step.Deliveries, step.Work, step.Audit.Length); return step;
    }
    private string Train(Experiment008D2Subject subject, int round, int cell, bool outcome, string category)
    {
        long start = subject.Tick; var inputs = _schedule.Events(start, round, cell, outcome, condition == "S"); long qt = inputs.Single(e => e.Port is 0 or 1).Tick;
        var before = subject.Evidence(); var step = Advance(subject, inputs, start + 40, category, new { round, cell, operation = "training" });
        string response = Experiment008C1BDiagnostics.Classify(step.Outputs, qt, qt + 4, true);
        if (category == "exception") _exceptionEpisodes++; else { _liveEpisodes++; _episodes.Add(new { round, cell, outcome, probability = development ? (double?)null : _schedule.Probability(round, cell), majority = development ? (bool?)null : _schedule.Majority(round, cell), response, before, after = subject.Evidence() }); }
        return response;
    }
    private object Probe(Experiment008D2Subject source, string category, int round, int cell, string intervention = "none")
    {
        string unchanged = source.Fingerprint(); var clone = source.Clone(intervention); long ct = clone.Tick + 1, qt = ct + 3;
        var inputs = new List<Experiment008C2Event>(); if (intervention != "missing-context") inputs.Add(new(ct, 6, (byte)(cell / 2 + 1))); inputs.Add(new(qt, cell % 2, 3));
        var evidence = clone.Evidence(); var step = Advance(clone, inputs.ToArray(), Experiment008D2Profile.ProbeEnd(ct, qt), category, new { round, cell, intervention, operation = "probe" });
        string response = Experiment008C1BDiagnostics.Classify(step.Outputs, qt, qt + 4, true); bool valid = response is "positive" or "none", prediction = response == "positive";
        bool[] heldOut = development ? [] : Enumerable.Range(0, 32).Select(draw => _schedule.Draw("heldout/" + category + "/" + intervention, round, cell, draw)).ToArray();
        var result = new { category, round, cell, intervention, evidence = evidence[cell], response, outputs = step.Outputs.Select(t => t - qt).ToArray(), majority = development ? (bool?)null : _schedule.Majority(round, cell), probability = development ? (double?)null : _schedule.Probability(round, cell), expectedAccuracy = development ? (double?)null : valid ? prediction ? _schedule.Probability(round, cell) : 1 - _schedule.Probability(round, cell) : 0, heldOut = heldOut.Select(x => x ? 1 : 0).ToArray(), sampledCorrect = heldOut.Count(o => valid && prediction == o) };
        trace.Write(new { kind = "evaluation", category = "held-out", result }); Charge("held-out", 0, 0, 0, heldOut.Length); _observations.Add(result); _probes++;
        if (source.Fingerprint() != unchanged) throw new InvalidOperationException("Diagnostic leaked into source"); return result;
    }
    private void Grid(Experiment008D2Subject source, string category, int round, string intervention = "none") { for (int cell = 0; cell < 4; cell++) Probe(source, category, round, cell, intervention); }
    /// <summary>Runs every registered operation and serializes explicit failure rather than silently replacing a history.</summary>
    public object Run()
    {
        string status = "COMPLETE"; string? error = null;
        try
        {
            var initial = _live.InitialAudit(); trace.Write(new { kind = "initial", category = "acquisition", state = _live.Snapshot(), audit = initial }); Charge("acquisition", 0, 0, initial.Length);
            for (int round = 0; round < 40; round++)
            {
                string category = round < 12 ? "acquisition" : round < 24 ? "stationary" : "reversal";
                foreach (int cell in _schedule.Order(round)) Train(_live, round, cell, _schedule.Outcome(round, cell), category);
                if (round == 11 || round is 15 or 19 or 23 || round >= 24 && round % 2 == 1) Grid(_live, category, round);
                if (round == 23)
                {
                    Grid(_live, "repeatability", round);
                    string unchanged = _live.Fingerprint();
                    for (int cell = 0; cell < 4; cell++)
                    {
                        var clone = _live.Clone(); var before = clone.Evidence(); bool contrary = development ? before[cell] <= 0 : !_schedule.Majority(round, cell);
                        Train(clone, round, cell, contrary, "exception"); var after = clone.Evidence(); var result = Probe(clone, "exception", round, cell);
                        _exceptions.Add(new { cell, before = before[cell], after = after[cell], contrary, result });
                    }
                    if (_live.Fingerprint() != unchanged) throw new InvalidOperationException("Exception branch changed training instance");
                }
            }
            Advance(_live, [], _live.Tick + 40, "retention", new { operation = "rest" }); Grid(_live, "retention", 39);
            foreach (string intervention in new[] { "program", "config", "snapshot", "missing-context" }) Grid(_live, "causal", 39, intervention);
            if (_liveEpisodes != 160 || _exceptionEpisodes != 4 || _probes != 76) throw new InvalidOperationException("Incomplete protocol");
        }
        catch (Exception e) { status = "TECHNICAL_FAILURE"; error = e.ToString(); }
        try { Charge("infrastructure", 0, 0, 0); } catch (Exception e) { status = "TECHNICAL_FAILURE"; error = e.ToString(); }
        trace.Write(new { kind = "case-end", category = "infrastructure", status, error, total = Total, costs = _costs, final = _live.Snapshot() });
        return new { version = "ANAM-008D-v3", profile = Experiment008D2Profile.Name, index, condition, development, seed = _schedule.Seed, family = _schedule.Family, changeOffset = _schedule.ChangeOffset, status, error, liveEpisodes = _liveEpisodes, exceptionEpisodes = _exceptionEpisodes, probes = _probes, maxVmAudit = _maxAudit, total = Total, costs = _costs, observations = _observations, episodes = _episodes, exceptions = _exceptions, finalEvidence = _live.Evidence(), fsmCapacity = condition == "F" ? (int?)Experiment008DFsm.LogicalCapacityBytes : null };
    }
}

