using Anam.Engine;

namespace Anam.Experiments;

/// <summary>Bounded scheduler and observation adapter. Only VM instructions construct, archive and publish programs.</summary>
public sealed class Experiment007FC2Session
{
    private readonly Experiment007FC2GlialDomain[] _cells;
    private readonly string _ablation;
    private readonly List<GlialTransition> _audit = new(512);
    private int _attempts;
    private long _trainingRevision;
    /// <summary>Underlying computational machine; callers must checkpoint this session, not just the machine.</summary>
    public NeuralMachine Machine { get; }
    /// <summary>Selected engineering control, fixed for the lifetime of a session.</summary>
    public GlialMode Mode { get; }
    /// <summary>Actual regulatory update count, separate from VM instruction accounting.</summary>
    public int RegulatoryUpdates => _audit.Count;
    /// <summary>All controls reserve 48 additional modeled bytes, without any extra program storage.</summary>
    public const int AdditionalModeledCellBytes = 2 * Experiment007FC2GlialDomain.ModeledBytes;
    /// <summary>Equal reservation in every control: 512 diagnostic transitions at 128 logical bytes each.</summary>
    public const int AdditionalModeledAuditBytes = 512 * 128;
    /// <summary>Episode counter, mode, diagnostic cursor and padding; host object headers are measured separately.</summary>
    public const int AdditionalModeledSchedulerBytes = 16;
    /// <summary>Constructs a correctly matched opt-in configuration; original uses the untouched historical compiler.</summary>
    public static Experiment007FC2Session Create(GlialMode mode, Experiment007EPolicy policy, int seed,
        string condition="full", bool feedbackEnabled=true, bool editingEnabled=true, bool publicationEnabled=true)
        => new(mode==GlialMode.Original ? Experiment007FANetwork.Create(policy,seed,condition,feedbackEnabled,editingEnabled,publicationEnabled) :
            Experiment007FC1Network.Create(policy,seed,condition,feedbackEnabled,editingEnabled,publicationEnabled),mode);
    /// <summary>Creates an opt-in session; no existing network factory changes.</summary>
    public Experiment007FC2Session(NeuralMachine machine, GlialMode mode, string ablation="full")
    {
        if (!Enum.IsDefined(mode) || !machine.Core.IsFrozen || machine.ReadMemory(3)[132]!=0 || machine.Options.NeuronCount!=8 || machine.Options.MemoryBytes!=256)
            throw new ArgumentException("Glial sessions require a fresh, frozen eight-neuron machine with 256-byte RAM.");
        _ablation=ablation; Machine = machine; Mode = mode; _cells = [new(0, 1), new(1, 4)];
    }
    private Experiment007FC2Session(NeuralMachine machine, GlialMode mode, Experiment007FC2GlialDomain[] cells, int attempts, long revision, GlialTransition[] audit, string ablation)
    { _ablation=ablation; Machine = machine; Mode = mode; _cells = cells; _attempts = attempts; _trainingRevision=revision; _audit.AddRange(audit); }
    /// <summary>Returns detached audit records; the regulator never reads this diagnostic history.</summary>
    public GlialTransition[] ReadAudit() => _audit.ToArray();
    /// <summary>Captures the entire session at a completed candidate boundary.</summary>
    public Func<Experiment007FC2Session> CaptureCheckpoint()
    {
        if (Machine.ReadMemory(3)[253] != 0) throw new InvalidOperationException("Pending retention phase.");
        var machine = Machine.CaptureCheckpoint(); var states = _cells.Select(c => c.Snapshot()).ToArray();
        var audit = ReadAudit(); var attempts = _attempts; var mode = Mode; var revision=_trainingRevision;
        return () => new(machine.Restore(), mode, states.Select(s => Experiment007FC2GlialDomain.Restore(s)).ToArray(), attempts, revision, audit, _ablation);
    }
    /// <summary>Runs one complete candidate attempt, including the explicit advice/retention phase.</summary>
    public void Step()
    {
        if (_attempts >= 256 || Machine.ReadMemory(3)[134] != 0) return;
        if (_attempts==0) _trainingRevision=Machine.CircuitTrainingRevision;
        if (_trainingRevision!=Machine.CircuitTrainingRevision) throw new InvalidOperationException("Training conditions changed; archived reference rewards are no longer comparable.");
        if (Mode == GlialMode.Original) { Experiment007DRunner.Run(Machine, 1); _attempts++; return; }
        var before = Machine.ReadMemory(3); Wake(0); var after = Machine.ReadMemory(3); _attempts++;
        var pending = after[253] == 1; var candidate = (ushort)(after[135] | after[136] << 8);
        var parent = after[153]; var start = parent == 0 ? 171 : 188;
        var referenced = after[152] != 0 && parent < before[156];
        byte changed = 3;
        if (referenced)
        {
            changed = 0;
            for (var endpoint = 0; endpoint < 2; endpoint++)
                if (!before.AsSpan(start + 3 * endpoint, 3).SequenceEqual(after.AsSpan(138 + 3 * endpoint, 3))) changed |= (byte)(1 << endpoint);
        }
        ushort referenceIdentity = referenced ? (ushort)(before[parent == 0 ? 186 : 247] | before[parent == 0 ? 187 : 248] << 8) : (ushort)0;
        byte unchangedEndpoint = changed == 1 ? (byte)4 : changed == 2 ? (byte)1 : (byte)0;
        // Only the already recorded hash crosses this diagnostic boundary; no evaluator correctness is read.
        var unchangedHash = unchangedEndpoint == 0 ? null : Machine.ReadCircuitAudit().FirstOrDefault(a => a.Number == referenceIdentity)?
            .Programs?.FirstOrDefault(p => p.Target == unchangedEndpoint)?.Sha256;
        byte packet = 0;
        for (var endpoint = 0; endpoint < 2; endpoint++)
        {
            uint signature = 0; var ready = pending && after[200] == 2 && after[201] == 4;
            for (var row = 0; row < 4; row++)
            {
                var offset = 207 + 10 * row + 5 * endpoint;
                ready &= after[offset + 1] == 7;
                signature |= (uint)after[offset] << (8 * row);
            }
            var input = new GlialObservation((byte)(endpoint == 0 ? 1 : 4), candidate, ready, ready, signature, changed,
                pending ? after[144] : (byte)0, referenced ? before[parent == 0 ? 185 : 246] : (byte)0);
            // B keeps reserved inert cells. D runs the identical update machinery but emits a neutral packet.
            if (Mode == GlialMode.EndpointOnly) continue;
            if (_ablation == "scrambled-local") input = input with { ChangedEndpoints=(byte)(((changed & 1)<<1)|((changed & 2)>>1)) };
            var transition = _cells[endpoint].Update(input, Mode == GlialMode.ZeroEligibility || _ablation=="zero-eligibility", Mode == GlialMode.ActivityOnly,
                Mode == GlialMode.NoDecay || _ablation=="no-expiry-decay", _ablation=="no-expiry-decay", _ablation=="no-stability");
            var birthA = (ushort)(after[186] | after[187] << 8); var birthB = (ushort)(after[247] | after[248] << 8);
            var bound = transition.Signal.EncodeForArchive(candidate, birthA, birthB, after[156]);
            transition = transition with { ReferenceCandidate=referenceIdentity, UnchangedEndpoint=unchangedEndpoint, UnchangedProgramSha256=unchangedHash,
                FirstArchiveIdentity=birthA, SecondArchiveIdentity=birthB, BoundAdvice=bound, EmittedAdvice=Mode==GlialMode.Sham ? (byte)0 : bound };
            if (_audit.Count == 512) throw new InvalidOperationException("Bounded glial audit exhausted.");
            _audit.Add(transition);
            if (Mode == GlialMode.Sham || !transition.Signal.Protect) continue;
            packet |= transition.EmittedAdvice;
        }
        if (pending) Wake(packet);
    }
    private void Wake(byte advice)
    {
        var tick = Machine.CurrentTick;
        if (!Machine.Environment.ScheduleV3(3, advice, checked((ushort)(tick + 1)), tick + 1, tick + 2)) throw new InvalidOperationException("Wake-up rejected.");
        Machine.RunUntil(tick + 3);
        if (Machine.GetStatistics().Faults != 0) throw new InvalidOperationException("VM fault; no host retry.");
    }
}
