namespace Anam.Engine;

public sealed partial class NeuralMachine
{
    private CircuitTrialOutcome TrialCircuit(int author, int pc, int availableInstructions)
    {
        ClearBehaviorResponse(author);
        if (!_proposals.TryGetValue(author, out var p) || _circuitLimits is not { } limits) return default;
        if (p.TrialConsumed) return default;
        p.TrialConsumed = true;
        p.TrialValid = false;
        var before = Hash(CaptureCircuitState(p.Members));
        long instructions = 0, events = 0; byte score = 0;
        var evaluations = new List<CircuitEvaluation>();
        var reason = "Evaluated";
        var valid = true;
        int? localEndpoint=null;
        string? scoreContract=limits.DirectLocalScoreVersion==1?"007G-direct-local-v1/invalid-request":null;
        try
        {
            if(limits.DirectLocalScoreVersion==1)
            {
                var request=_neurons[author].Memory[244];
                if(request>1)throw new InvalidOperationException("Invalid diagnostic score request");
                scoreContract=request==0?"007G-direct-local-v1/local":"007G-direct-local-v1/final-joint";
                if(request==0)localEndpoint=_neurons[author].Memory[153] switch {0=>0,3=>1,_=>throw new InvalidOperationException("Invalid diagnostic endpoint request")};
            }
            if (p.TrainingVersion != _trainingVersion || before != p.BaseHash) throw new InvalidOperationException("Stale snapshot or training version.");
            if (_training.Length == 0) throw new InvalidOperationException("No public training cases.");
            if (_training.Any(c => c.Inputs.Any(i => !p.Members.Contains(i.Target)))) throw new InvalidOperationException("Training input crosses circuit boundary.");
            var budget = Math.Min(availableInstructions, limits.MaximumInstructions);
            var sampleIndex = -1;
            foreach (var sample in _training)
            {
                sampleIndex++;
                CircuitEvaluation? first = null;
                for (var replay = 0; replay < 2; replay++)
                {
                    _activeCancellation.ThrowIfCancellationRequested();
                    if (instructions >= budget || events >= limits.MaximumEvents) throw new InvalidOperationException("Trial instruction/event budget exhausted.");
                    var fork = p.BaseMachine.ForkCircuit(p.Members, limits);
                    fork.ApplyCircuitEdits(p);
                    fork._forkInstructionsRemaining = budget - (int)instructions;
                    fork._forkEventsRemaining = limits.MaximumEvents - (int)events;
                    var correlation = 1 + fork._inboxesV2.Values.Select(i => (int)i.Correlation).DefaultIfEmpty(0).Max();
                    if (correlation > ushort.MaxValue || fork.CurrentTick > long.MaxValue - limits.TicksPerCase)
                        throw new InvalidOperationException("Trial correlation/time exhausted.");
                    if (limits.ContractVersion == 4)
                    {
                        fork.ClearOutputObservations();
                        if (!fork.BeginOutputObservation((ushort)correlation)) throw new InvalidOperationException("Observation capacity.");
                    }
                    var end = fork.CurrentTick + limits.TicksPerCase;
                    foreach (var input in sample.Inputs)
                        if (!(Options.CorrelationProtocolVersion == 3 ? fork.Environment.ScheduleV3(input.Target, input.Value, (ushort)correlation, fork.CurrentTick + 1, end) : fork.Environment.ScheduleV2(input.Target, input.Value, (ushort)correlation, fork.CurrentTick + 1, end)))
                            throw new InvalidOperationException("Trial input/queue budget exhausted.");
                    string? fault = null;
                    try { fork.RunUntil(end, _activeCancellation); }
                    catch (InvalidOperationException ex) { fault = ex.Message; }
                    var stats = fork.GetStatistics();
                    instructions += stats.ExecutedInstructions; events += fork._forkEventsProcessed;
                    var memory = fork.ReadMemory(limits.OutputNeuron);
                    var ready = memory[1] == 1 && (memory[2] | memory[3] << 8) == correlation;
                    var executionValid = fault == null && stats.Faults == 0 && stats.PendingSpikes == 0;
                    var snapshot = fork.CaptureProtocolSnapshot();
                    var evaluation = new CircuitEvaluation(executionValid, memory[0], ready,
                        ready && memory[0] == sample.ExpectedOutput, stats.ExecutedInstructions,
                        fork._forkEventsProcessed, Hash(snapshot), snapshot, fork.ReadAudit().ToArray());
                    if (limits.ContractVersion == 4)
                    {
                        var outputs = fork.ReadOutputObservations((ushort)correlation);
                        evaluation = evaluation with { Outputs = outputs, Communication = fork.CaptureCommunicationSnapshot(),
                            Correct = executionValid && JointOutputEvaluator.IsCorrect(outputs, (ushort)correlation, limits.OutputEndpoints!, _jointTraining[sampleIndex].ExpectedOutputs) };
                    }
                    evaluations.Add(evaluation);
                    if (!executionValid) throw new InvalidOperationException(fault ?? "Candidate VM fault or unfinished queue.");
                    if (first == null) first = evaluation;
                    else if (!CircuitReplayVerifier.Matches(first, evaluation)) throw new InvalidOperationException("Replay divergence.");
                }
                if(localEndpoint is int endpoint)
                {
                    var actual=first!.Outputs;
                    if(actual is not {Length:2}||actual.Any(o=>!o.Ready||!o.Completed||!o.ExecutionValid))
                        throw new InvalidOperationException("Incomplete diagnostic output");
                    if(actual[endpoint].Endpoint!=limits.OutputEndpoints![endpoint])throw new InvalidOperationException("Diagnostic endpoint mapping");
                    if(actual[endpoint].Value==_jointTraining[sampleIndex].ExpectedOutputs[endpoint])score++;
                }
                else if (first!.Correct) score++;
            }
        }
        catch (InvalidOperationException ex) { valid = false; reason = ex.Message; }
        var after = Hash(CaptureCircuitState(p.Members));
        if (before != after) { valid = false; reason = "Live state isolation violation."; }
        // A direct local diagnostic trial is valid feedback, but never authorizes publication.
        p.TrialValid = valid && localEndpoint == null;
        WriteBehaviorResponse(author, valid, evaluations, instructions);
        var exposed = valid && limits.FeedbackEnabled ? score : (byte)0;
        _circuitAudit[p.AuditIndex] = _circuitAudit[p.AuditIndex] with {
            Status = reason, EvaluationStatus = reason, ExecutionValid = valid, TrainingScore = score, ExposedScore = exposed,
            ScoreContract=scoreContract,RequestedEndpoint=localEndpoint is int selected?limits.OutputEndpoints![selected]:null,
            Instructions = instructions, Events = events, LiveBeforeTrialSha256 = before, LiveAfterTrialSha256 = after,
            Evaluations = evaluations.ToArray()
        };
        Record("Neuron", author, pc, "circuit-trial", p.ProgramTarget, valid, before, after,
            $"proposal={_circuitAudit[p.AuditIndex].Number};valid={valid};score={exposed};instructions={instructions};events={events};{reason}");
        return new(valid ? (byte)1 : (byte)0, exposed, checked((int)instructions));
    }
}
