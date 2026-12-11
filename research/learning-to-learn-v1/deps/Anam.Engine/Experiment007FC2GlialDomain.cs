using System.Buffers.Binary;

namespace Anam.Engine;

/// <summary>Version-one synthetic astrocyte: a 16-byte local cell, with no machine or program access.</summary>
public sealed class Experiment007FC2GlialDomain
{
    private readonly byte[] _state;
    /// <summary>Exact mutable modeled state size; immutable topology uses eight additional reserved bytes.</summary>
    public const int StateBytes = 16;
    /// <summary>Fixed total modeled allocation including topology and rule-version configuration.</summary>
    public const int ModeledBytes = 24;
    /// <summary>Creates one endpoint-local cell, incident to fixed sensory sources zero and two.</summary>
    public Experiment007FC2GlialDomain(byte domain, byte endpoint)
    {
        if (domain > 1 || endpoint != (domain == 0 ? 1 : 4)) throw new ArgumentOutOfRangeException(nameof(endpoint));
        _state = new byte[StateBytes]; _state[0] = 1; _state[1] = domain; _state[2] = endpoint;
    }
    /// <summary>Copies all state; detached snapshots cannot modify this cell.</summary>
    public byte[] Snapshot() => (byte[])_state.Clone();
    /// <summary>Restores an exact validated cell state.</summary>
    public static Experiment007FC2GlialDomain Restore(ReadOnlySpan<byte> state)
    {
        if (state.Length != StateBytes || state[0] != 1 || state[3] > 15 || state[4] > 8 || state[5] > 8 || state[14] > 1 || state[15] != 0 || BinaryPrimitives.ReadUInt16LittleEndian(state[12..])>256)
            throw new ArgumentException("Malformed glial snapshot.", nameof(state));
        var cell = new Experiment007FC2GlialDomain(state[1], state[2]); state.CopyTo(cell._state); return cell;
    }
    /// <summary>Applies one candidate-clock update. Nonlocal events are rejected without changing state.</summary>
    public GlialTransition Update(GlialObservation observation, bool zeroEligibility = false,
        bool activityOnly = false, bool disableDecay = false, bool disableExpiry = false, bool disableStability = false)
    {
        if (observation.Endpoint != _state[2] || observation.Candidate is < 1 or > 256 || observation.ChangedEndpoints > 3 ||
            observation.AggregateReward > 4 || observation.ReferenceReward > 4)
            throw new ArgumentException("Observation outside local domain or bounded episode.", nameof(observation));
        var before = Convert.ToHexString(_state);
        var previous = BinaryPrimitives.ReadUInt16LittleEndian(_state.AsSpan(12));
        var wasProtected = _state[5] != 0 && _state[4] != 0 && _state[3] >= 3;
        if (!disableDecay)
        {
            if (_state[3] > 0) _state[3]--;
            if (_state[4] > 0) _state[4]--;
        }
        // Hard lease age is independent of the decay ablation: protection can never be immortal.
        if (!disableExpiry && _state[5] > 0) _state[5]--;
        var conditional = observation.Ready && observation.Active && !activityOnly &&
            observation.ChangedEndpoints == (1 << _state[1]) && observation.AggregateReward > observation.ReferenceReward;
        var reason = "decay";
        if (observation.Active && observation.Ready)
        {
            var activity = BinaryPrimitives.ReadUInt16LittleEndian(_state.AsSpan(6));
            BinaryPrimitives.WriteUInt16LittleEndian(_state.AsSpan(6), (ushort)Math.Min(ushort.MaxValue, activity + 1));
            if (_state[5] == 0 || conditional && previous != observation.Candidate)
            {
                if (previous != observation.Candidate) { _state[3] = 0; _state[4] = 0; }
                _state[3] = (byte)Math.Min(15, _state[3] + 1 + (_state[14] == 0 || BinaryPrimitives.ReadUInt32LittleEndian(_state.AsSpan(8)) != observation.Behavior ? 1 : 0));
                BinaryPrimitives.WriteUInt16LittleEndian(_state.AsSpan(12), observation.Candidate);
                BinaryPrimitives.WriteUInt32LittleEndian(_state.AsSpan(8), observation.Behavior); _state[14] = 1;
                reason = "valid-local-activity";
            }
            if (conditional && previous != observation.Candidate)
            {
                _state[3] = (byte)Math.Min(15, _state[3] + 6); _state[4] = 8; _state[5] = 8;
                reason = "conditional-joint-improvement-not-individual-correctness";
            }
        }
        if (zeroEligibility) _state[3] = 0;
        if (disableStability) _state[4] = 0;
        var protect = _state[5] != 0 && _state[4] != 0 && _state[3] >= 3;
        if (wasProtected && !protect) reason = "expired";
        var signal = new GlialSignal(BinaryPrimitives.ReadUInt16LittleEndian(_state.AsSpan(12)), protect, wasProtected && !protect);
        return new(_state[1], _state[2], observation, before, Convert.ToHexString(_state), signal, reason);
    }
}
