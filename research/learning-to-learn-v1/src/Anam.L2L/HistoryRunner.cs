namespace Anam.L2L;

internal sealed record Costs(long Instructions = 0, long Deliveries = 0, long Transmissions = 0,
    long AuditRecords = 0, long Clones = 0, long Predictions = 0, long Observations = 0)
{
    public static Costs Read(FeatureLearner learner)
    {
        var w = learner.Work;
        return new(w.Instructions, w.Deliveries, w.Transmissions, w.AuditRecords, w.Clones,
            w.Predictions, w.Observations);
    }

    public static Costs operator +(Costs a, Costs b) => new(
        checked(a.Instructions + b.Instructions), checked(a.Deliveries + b.Deliveries),
        checked(a.Transmissions + b.Transmissions), checked(a.AuditRecords + b.AuditRecords),
        checked(a.Clones + b.Clones), checked(a.Predictions + b.Predictions),
        checked(a.Observations + b.Observations));
}

internal sealed class LearningScores(int tasks, int events)
{
    public int[] TaskErrors { get; } = new int[tasks];
    public int[] PositionErrors { get; } = new int[events];
    public int Errors => TaskErrors.Sum();
    public int N { get; private set; }
    public int RegulatorChanges { get; private set; }
    public void Record(int task, int position, int response, int outcome, int before, int after)
    {
        N++;
        if (before != after) RegulatorChanges++;
        if (response == outcome) return;
        TaskErrors[task]++;
        PositionErrors[position]++;
    }
}

internal sealed class HistoryRunner(StudyPlan plan, HistoryPlan history, EvidenceWriter evidence)
{
    private readonly EnvironmentSchedule schedule = new(history);
    private Costs total = new();
    private int peakResidentAudit;
    private long traceRows;

    public object Run()
    {
        var sources = new List<object>();
        var branches = new List<object>();
        Trace("historyStart", new { history.Seed, sourceAxis = history.Axis,
            targetAxis = schedule.Targets[0].Axis, history.Mismatch });
        foreach (var config in plan.Configurations)
        {
            var parent = new FeatureLearner(config.Mode, config.Bound);
            var sourceScores = new LearningScores(EnvironmentSchedule.SourceTasks, EnvironmentSchedule.SourceEvents);
            Costs sourceWork = new();
            for (int i = 0; i < schedule.Sources.Length; i++)
            {
                if (i == 0)
                {
                    AssertClean(parent, 0);
                    Trace("initialization", new { config.Id, config.Mode, config.Bound, phase = "source",
                        task = 0, state = parent.State, fingerprint = parent.Fingerprint(), work = Costs.Read(parent) });
                }
                else
                {
                    parent = Fork(parent, config.Id, null, "source", i, true);
                }
                RunTask(parent, config.Id, null, schedule.Sources[i], sourceScores);
                var work = Charge(parent, config.Id, null, schedule.Sources[i], i != 0);
                sourceWork += work;
            }
            int acquired = parent.Regulator;
            string sourceFingerprint = parent.Fingerprint();
            sources.Add(new { configuration = config.Id, config.Mode, config.Bound, work = sourceWork,
                regulator = acquired, sourceScores.N, sourceScores.Errors, sourceScores.RegulatorChanges,
                sourceScores.TaskErrors, sourceFingerprint });
            foreach (var branch in config.Branches)
            {
                var scores = new LearningScores(EnvironmentSchedule.TargetTasks, EnvironmentSchedule.TargetEvents);
                Costs branchWork = new();
                foreach (var target in schedule.Targets)
                {
                    var child = Fork(parent, config.Id, branch.Id, "target", target.Task, branch.RetainRegulator);
                    RunTask(child, config.Id, branch.Id, target, scores);
                    branchWork += Charge(child, config.Id, branch.Id, target, true);
                }
                Require(parent.Fingerprint() == sourceFingerprint, "Target activity changed its source snapshot.");
                branches.Add(new { branch.Id, configuration = config.Id, config.Mode, branch.RetainRegulator,
                    initialRegulator = branch.RetainRegulator ? acquired : 0,
                    scores.Errors, scores.N, scores.TaskErrors, scores.PositionErrors,
                    scores.RegulatorChanges, work = branchWork });
            }
        }
        RequireCounts(total, plan.Configurations.Length * 48 + branches.Count * 32,
            plan.Configurations.Length * 3 + branches.Count * 4);
        Trace("historyCompleted", new { work = total, branches = branches.Count, peakResidentAudit });
        long expectedRows = 2L + plan.Configurations.Length * (4L + 48L * 2) + branches.Count * (4L + 32L * 2);
        Require(traceRows == expectedRows, "Trace event count mismatch.");
        CheckCaps(total);
        return new { history.Id, history.Seed, history.Axis, history.Mismatch, sources, branches,
            work = total, traceRows, peakResidentAudit, auditAndEvidence = total.AuditRecords + traceRows };
    }

    private FeatureLearner Fork(FeatureLearner parent, string config, string? branch, string phase,
        int task, bool retainRegulator)
    {
        var sourceState = parent.State;
        Require(!sourceState.Pending, "Task boundary has pending feedback.");
        string before = parent.Fingerprint();
        Costs incurred = Costs.Read(parent);
        var child = parent.Fork(retainRegulator);
        Require(parent.Fingerprint() == before && Costs.Read(parent) == incurred,
            "Fork changed source state or failed to bill work exclusively to the new clone.");
        AssertClean(child, retainRegulator ? sourceState.Regulator : 0);
        Trace("intervention", new { config, branch, phase, task, retainRegulator, sourceState,
            sourceFingerprint = before, state = child.State, fingerprint = child.Fingerprint(), work = Costs.Read(child) });
        return child;
    }

    private static void AssertClean(FeatureLearner learner, int regulator)
    {
        var s = learner.State;
        Require(s.Regulator == regulator && !s.Pending && s.Cue == 0 && s.Prediction == 0 &&
            s.ExpertVotes.Length == 2 && s.ExpertVotes.All(x => x == 0) &&
            s.CueVotes.Length == 4 && s.CueVotes.All(x => x == 0) &&
            s.ExpertPredictions.Length == 2 && s.ExpertPredictions.All(x => x == 0),
            "Transfer failed to isolate the retained regulator from cue, fast state or task answers.");
    }

    private void RunTask(FeatureLearner learner, string config, string? branch, TaskSequence task,
        LearningScores scores)
    {
        for (int i = 0; i < task.Trials.Length; i++)
        {
            var trial = task.Trials[i];
            var before = learner.State;
            Require(!before.Pending, "New cue arrived before the preceding observation.");
            int prediction = learner.Predict(trial.Cue);
            var decision = learner.State;
            Require(prediction is 0 or 1 && decision.Pending && decision.Cue == trial.Cue &&
                decision.Prediction == prediction && before.Regulator == decision.Regulator,
                "Invalid prediction or causal order.");
            if (i == 0) Require(prediction == 0, "First response carried task-specific polarity.");
            // This record is serialized before Observe. Evaluator-only outcome and regime stay outside the learner.
            Trace("prediction", new { config, branch, phase = task.Phase, task = task.Task, position = i,
                observation = trial.Cue, before, decision, prediction, work = Costs.Read(learner) });
            Guard(learner);
            learner.Observe(trial.Outcome);
            var after = learner.State;
            Require(!after.Pending, "Outcome failed to close its prediction.");
            scores.Record(task.Task, i, prediction, trial.Outcome, decision.Regulator, after.Regulator);
            Trace("observation", new { config, branch, phase = task.Phase, task = task.Task, position = i,
                observation = trial.Outcome, trial.Flipped, task.Axis, task.Polarity, after, work = Costs.Read(learner) });
            Guard(learner);
        }
    }

    private Costs Charge(FeatureLearner learner, string config, string? branch, TaskSequence task, bool cloned)
    {
        var run = Costs.Read(learner);
        RequireCounts(run, task.Trials.Length, cloned ? 1 : 0);
        long emitted = 0;
        foreach (var row in learner.Audit())
        {
            evidence.Audit(new { history = history.Id, config, branch, phase = task.Phase, task = task.Task,
                index = emitted++, row });
        }
        Require(run.AuditRecords == emitted, "Audited row count does not match the incremental VM ledger.");
        total += run;
        return run;
    }

    private static void RequireCounts(Costs cost, int opportunities, int clones)
    {
        Require(cost.Predictions == opportunities && cost.Observations == opportunities &&
            cost.Deliveries == 3L * opportunities && cost.Transmissions == opportunities &&
            cost.Clones == clones && cost.Instructions > 0 && cost.AuditRecords > 0,
            "Incomplete VM workload, event routing or intervention accounting.");
    }

    private void Guard(FeatureLearner active)
    {
        peakResidentAudit = Math.Max(peakResidentAudit, active.ResidentAuditRecords);
        CheckCaps(total + Costs.Read(active));
    }

    private void CheckCaps(Costs accumulated)
    {
        if (accumulated.Instructions > plan.InstructionCap || accumulated.Deliveries > plan.DeliveryCap ||
            accumulated.AuditRecords + traceRows > plan.TraceCap || peakResidentAudit > plan.VmAuditCap)
            throw new InvalidDataException("Registered complete-history work ceiling exceeded.");
    }

    private void Trace(string type, object payload)
    {
        evidence.Trace(new { history = history.Id, index = traceRows, type, payload });
        traceRows++;
    }

    private static void Require(bool condition, string failure)
    {
        if (!condition) throw new InvalidDataException(failure);
    }
}
