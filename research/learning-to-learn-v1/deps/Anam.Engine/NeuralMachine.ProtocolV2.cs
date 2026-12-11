namespace Anam.Engine;

public sealed partial class NeuralMachine
{
    private Dictionary<int, SpikeInboxV2> _inboxesV2 = [];

    /// <summary>Copies v1 and v2 state for diagnostics; this is not a restoration API.</summary>
    public ProtocolSnapshotV2 CaptureProtocolSnapshot() => new(CaptureSnapshot(),
        _inboxesV2.OrderBy(p => p.Key).Select(p => p.Value.Snapshot(p.Key)).ToArray(),
        _queue.UnorderedItems.Select(p => p.Element).Where(e => e.Envelope.HasValue)
            .OrderBy(e => e.Tick).ThenBy(e => e.Sequence).Select(e => e.Envelope!.Value).ToArray());

    internal bool ScheduleInputV2(int target, byte payload, ushort correlation, long deliveryTick, long deadline, SpikeKind kind)
    {
        if (Options.CorrelationProtocolVersion != 0 || !Options.SpikeProtocolV2 || (uint)target >= _neurons.Length || correlation == 0 ||
            deliveryTick <= CurrentTick || deadline < deliveryTick || deadline - CurrentTick > 1024 ||
            kind is not (SpikeKind.Data or SpikeKind.Feedback) || (kind == SpikeKind.Feedback && payload > 1) || _queue.Count >= Options.MaximumPendingEvents || _nextSequence == long.MaxValue)
            return false;
        EnsureAuditCapacity(1);
        var e = new SpikeEnvelopeV2(2, 255, (byte)target, payload, kind, correlation, deadline);
        Record("Environment", 255, -1, "input-v2", target, true, "", "",
            $"sequence={_nextSequence};delivery={deliveryTick};kind={kind};correlation={correlation};payload={payload};deadline={deadline}");
        Queue(new SpikeEvent(deliveryTick, _nextSequence++, target, payload, kind, e));
        return true;
    }

    private bool AcceptEnvelope(SpikeEnvelopeV2 e)
    {
        var valid = e.Version == 2 && e.Target < _neurons.Length && (e.Source == 255 || e.Source < _neurons.Length) &&
            e.Correlation != 0 && e.Kind is SpikeKind.Data or SpikeKind.Feedback && CurrentTick <= e.Deadline;
        if (valid)
        {
            if (!_inboxesV2.TryGetValue(e.Target, out var inbox)) _inboxesV2[e.Target] = inbox = new SpikeInboxV2();
            valid = inbox.Accept(e);
        }
        Record("Substrate", e.Source, -1, "envelope-v2", e.Target, valid, "", "",
            $"version={e.Version};kind={e.Kind};correlation={e.Correlation};payload={e.Payload};deadline={e.Deadline}");
        return valid;
    }

    private void TransmitV2(int source, byte payload, SpikeEnvelopeV2 incoming)
    {
        // Exact digital bytes, including zero; conductance gates connectivity, never scales payload.
        EnsureAuditCapacity(_fabric.Outgoing(source).Count + 1);
        foreach (var link in _fabric.Outgoing(source))
        {
            if (link.EffectiveStrength(CurrentTick, Options.FrozenProgramsAndSynapses || !Options.StructuralPlasticityEnabled ? 0 : Options.DecayPerTick) < Options.PruneThreshold) continue;
            if (_queue.Count >= Options.MaximumPendingEvents || _nextSequence == long.MaxValue || CurrentTick == long.MaxValue)
            {
                if (Options.LocalPlasticityV1) throw new InvalidOperationException("Local-v1 transport queue exhausted.");
                if (incoming.Version == 3) throw new InvalidOperationException("V3 transport queue exhausted.");
                Record("Substrate", source, -1, "send-v2-full", link.Target, false, "", "", "Bounded drop");
                continue;
            }
            var e = incoming with { Source = (byte)source, Target = (byte)link.Target, Payload = payload, Kind = SpikeKind.Data };
            Record("Neuron", source, -1, "send-v2", link.Target, true, "", "",
                $"sequence={_nextSequence};delivery={CurrentTick + 1};correlation={e.Correlation};payload={payload};deadline={e.Deadline}");
            Queue(new SpikeEvent(CurrentTick + 1, _nextSequence++, link.Target, payload, SpikeKind.Data, e));
            _transmitted++;
        }
    }
}
