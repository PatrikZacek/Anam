using Anam.Engine;

namespace Anam.L2L;

/// <summary>Offline conventional model and causal fixtures. No evaluation worker uses this model to choose actions.</summary>
public static class FeatureMechanics
{
    public static object Verify()
    {
        var equivalence = new List<object>();
        foreach (var mode in new[] { "adaptive", "last", "accumulator", "symmetric", "axis0", "axis1", "fixed0", "fixed1" })
        foreach (int bound in (mode == "adaptive" ? new[] { 1, 4, 12 } : [4]))
        {
            var learner = new FeatureLearner(mode, bound);
            var reference = new Conventional(mode, bound);
            int observations = 0;
            int saturation = 0;

            // Exercise a neutral start, both signed saturations, repeated cues, and opposing axis histories.
            for (int i = 0; i < 128; i++)
            {
                int cue = i < 40 ? 0 : (i * 3 + i / 4) % 4;
                int outcome = i < 20 ? 1 : i < 40 ? 0 :
                    ((i < 84 ? cue >> 1 : cue & 1) ^ (i / 13 % 2 == 0 ? 1 : 0));
                int pred = learner.Predict(cue);
                int expected = reference.Predict(cue);
                var state = learner.State;
                Require(pred == expected && state.Prediction == expected && state.Pending &&
                    state.Cue == cue && state.ExpertPredictions.SequenceEqual(reference.Forecasts), "prequential decision");
                learner.Observe(outcome);
                reference.Observe(cue, outcome);
                state = learner.State;
                Require(!state.Pending && state.Regulator == reference.Prior &&
                    state.ExpertVotes.SequenceEqual(reference.Polarities) &&
                    state.CueVotes.SequenceEqual(reference.CueTable), "post-observation local state");
                if (reference.Polarities.Any(v => Math.Abs(v) == 12)) saturation++;
                observations++;
            }
            var w = learner.Work;
            MachineAuditEntry[] audit = learner.Audit().ToArray();
            Require(w.Observations == observations && w.Predictions == observations && w.Clones == 0 &&
                w.Deliveries == 3 * observations && w.Transmissions == observations &&
                audit.Count(a => a.Operation == "instruction" && a.Origin == "VM") == w.Instructions &&
                audit.Count(a => a.Operation == "activation" && a.Success) == w.Deliveries &&
                audit.Count(a => a.Operation == "send-v2" && a.Success && a.Actor == 0 && a.Target == 1) == observations &&
                audit.Length == w.AuditRecords && w.AuditRecords == learner.ResidentAuditRecords, "audit work identities");
            equivalence.Add(new { mode, bound, observations, conventionalPredictions = observations,
                conventionalOutcomeUpdates = observations, saturation, work = w });
        }

        // Independent exhaustive comparison with all four axis/polarity likelihoods before vote clipping.
        // Equal best axis fits favor axis 0; equal polarity fits for the chosen axis forecast zero.
        var symmetric = new FeatureLearner("symmetric", 4);
        int[,] mistakes = new int[2, 2];
        for (int i = 0; i < 12; i++)
        {
            int cue = (i + i / 4) % 4;
            int outcome = (cue & 1) ^ (i % 5 == 0 ? 1 : 0);
            int axis = Math.Min(mistakes[0, 0], mistakes[0, 1]) <= Math.Min(mistakes[1, 0], mistakes[1, 1]) ? 0 : 1;
            int expected = mistakes[axis, 0] == mistakes[axis, 1] ? 0 :
                (axis == 0 ? cue >> 1 : cue & 1) ^ (mistakes[axis, 0] < mistakes[axis, 1] ? 0 : 1);
            Require(symmetric.Predict(cue) == expected, "independent likelihood enumeration");
            symmetric.Observe(outcome);
            for (int f = 0; f < 2; f++)
            for (int polarity = 0; polarity < 2; polarity++)
                if (((f == 0 ? cue >> 1 : cue & 1) ^ polarity) != outcome) mistakes[f, polarity]++;
        }

        // A known axis1 source lets a reset change the processing of new evidence after one common outcome.
        var source = new FeatureLearner("adaptive", 4);
        for (int i = 0; i < 24; i++)
        {
            int cue = i % 4;
            source.Predict(cue);
            source.Observe(cue & 1);
        }
        Require(source.Regulator < 0, "experience-derived axis credit");
        string before = source.Fingerprint();
        var a = source.Fork(true);
        var b = source.Fork(false);
        Require(source.Fingerprint() == before && a.Regulator == source.Regulator && b.Regulator == 0, "detached transfer");
        Require(a.Work.Instructions == 0 && b.Work.Instructions == 0 && a.Work.AuditRecords == 0 &&
            b.Work.AuditRecords == 0 && a.Work.Clones == 1 && b.Work.Clones == 1, "clone accounting");
        Require(a.Predict(0) == 0 && b.Predict(0) == 0, "new-task first prediction");
        RequireIllegal(() => a.Fork(true));
        RequireIllegal(() => b.Predict(1));
        a.Observe(1);
        b.Observe(1);
        int experienced = a.Predict(1);
        int reset = b.Predict(1);
        Require(experienced == 0 && reset == 1, "causal change following the same new observation");
        a.Observe(0);
        b.Observe(0);
        RequireIllegal(() => b.Observe(1));
        Require(before == source.Fingerprint(), "sibling isolation");
        return new { version = 1, equivalence, likelihoodEnumeration = new { observations = 12, work = symmetric.Work },
            causal = new { sourceRegulator = source.Regulator,
            firstPredictionA = 0, firstPredictionB = 0, secondPredictionA = experienced, secondPredictionB = reset,
            sourceUnchanged = true, sourceWork = source.Work, retainedWork = a.Work, resetWork = b.Work } };
    }

    private static void Require(bool pass, string check)
    {
        if (!pass) throw new InvalidDataException("Mechanics mismatch in " + check);
    }

    private static void RequireIllegal(Action invalid)
    {
        try { invalid(); }
        catch (InvalidOperationException) { return; }
        throw new InvalidDataException("Invalid event ordering or fork was admitted.");
    }

    // An independently expressed ordinary bounded RAM model, used only for deterministic fixtures.
    private sealed class Conventional(string mode, int bound)
    {
        public int Prior { get; private set; }
        public int[] Polarities { get; } = [0, 0];
        public int[] CueTable { get; } = new int[4];
        public int[] Forecasts { get; } = [0, 0];

        public int Predict(int cue)
        {
            if (mode is "last" or "accumulator") return CueTable[cue] > 0 ? 1 : 0;
            for (int axis = 0; axis < 2; axis++)
                Forecasts[axis] = Polarities[axis] == 0 ? 0 :
                    (Polarities[axis] > 0 ? 1 : 0) ^ Bit(cue, axis);
            int prior = mode switch { "adaptive" => Prior, "fixed0" => bound, "fixed1" => -bound, _ => 0 };
            int axisToUse = mode switch { "axis0" => 0, "axis1" => 1, _ =>
                Math.Abs(Polarities[0]) + prior >= Math.Abs(Polarities[1]) ? 0 : 1 };
            return Forecasts[axisToUse];
        }

        public void Observe(int cue, int observation)
        {
            int update = observation == 1 ? 1 : -1;
            if (mode == "last") CueTable[cue] = update;
            else if (mode == "accumulator") CueTable[cue] = Math.Clamp(CueTable[cue] + update, -3, 3);
            else
            {
                if (mode == "adaptive")
                {
                    int advantage = (Forecasts[0] == observation ? 1 : 0) - (Forecasts[1] == observation ? 1 : 0);
                    Prior = Math.Clamp(Prior + advantage, -bound, bound);
                }
                for (int axis = 0; axis < 2; axis++)
                    Polarities[axis] = Math.Clamp(Polarities[axis] + (Bit(cue, axis) == 0 ? update : -update), -12, 12);
            }
        }

        private static int Bit(int cue, int axis) => axis == 0 ? cue >> 1 : cue & 1;
    }
}
