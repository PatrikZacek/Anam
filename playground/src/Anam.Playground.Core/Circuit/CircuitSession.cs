using System.Globalization;
using Anam.Engine;

namespace Anam.Playground.Circuits;

/// <summary>One observation from the machine's audit, translated to node ids.</summary>
/// <remarks>
/// Kinds: <c>input</c> (external byte scheduled), <c>queued</c> (a SEND put a packet on a wire),
/// <c>accepted</c> / <c>rejected</c> (the receiver's inbox decision), <c>activation</c> (a neuron ran; check
/// <see cref="Fault"/>). <see cref="ActivationId"/> names the recording to replay.
/// </remarks>
public sealed record CircuitEvent(
    int Index,
    long Tick,
    string Kind,
    string From,
    string? To,
    int Payload,
    int Correlation,
    int Revision,
    long? DeliveryTick = null,
    int? ActivationId = null,
    int? Instructions = null,
    string? Fault = null,
    string? Reason = null);

/// <summary>How much of each lifetime budget of the current machine is used.</summary>
public sealed record CircuitBudget(string Resource, long Used, long Limit);

/// <summary>Live state for the page: clock, queue, watched values and remaining capacity.</summary>
public sealed record CircuitSnapshot(
    bool Built,
    int Revision,
    long Tick,
    int Pending,
    string? Input,
    string? Halted,
    string? Fault,
    int NextCorrelation,
    IReadOnlyList<CircuitNodeState> Nodes,
    IReadOnlyList<CircuitBudget> Budgets);

/// <summary>One node as it is right now: physical slot, bytes used and the watched RAM cell.</summary>
public sealed record CircuitNodeState(string Id, int Slot, int Bytes, int? Watch, int? WatchValue);

/// <summary>Result of applying a design: either the new revision or the reasons it was refused.</summary>
public sealed record BuildResult(
    bool Ok,
    string? Mode,
    int Revision,
    IReadOnlyList<BuildError> Errors,
    string? Code = null);

/// <summary>A replay of one recorded activation, with the source and line map of the revision that produced it.</summary>
public sealed record CircuitTrace(
    ActivationTrace Trace,
    string NodeId,
    string NodeName,
    int Revision,
    string Source,
    IReadOnlyList<ProgramLine> Lines,
    bool SourceMapVerified);

/// <summary>
/// The Circuit Designer's machine: up to eight neurons on the eight physical slots of an audited local-v1 machine.
/// The page owns the design; this class owns assembly, validation, scheduling, execution and recordings.
/// </summary>
public sealed class CircuitSession
{
    public const int MaxNodes = 8;
    public const int InstructionBudget = 256;
    public const int MaxQueue = 32;
    public const int DeadlineTicks = 256;   // longer than any cascade: each wire delivers at most once per input
    public const int MaxNameLength = 40;
    public const int MaxSourceLength = 8_000;

    // Lifetime limits of the machine profile (SimulationOptions.Validate, NeuralMachine.RunUntilCore).
    public const int AuditLimit = 160_000;
    public const int DeliveryLimit = 8_192;
    public const long InstructionLimit = 2_000_000;
    public const int CorrelationLimit = 65_535;
    private const int AuditPerEvent = 2 * InstructionBudget + MaxQueue + 8;

    private readonly int auditLimit, deliveryLimit, correlationLimit;
    private readonly long instructionLimit;

    private NeuralMachine? machine;
    private readonly List<Revision> revisions = [];
    private Dictionary<string, int> slotOf = [];
    private readonly HashSet<int> usedSlots = [];
    private int nextCorrelation = 1;
    private int eventCursor;
    private int activeCorrelation;
    private string? halted;
    private string? fault;   // a neuron faulted: queued packets may still be stepped, new inputs wait for a fix

    /// <param name="limits">Lower lifetime limits, for tests of the near-limit guards. Never above the machine's own.</param>
    public CircuitSession((int Audit, int Deliveries, long Instructions, int Correlations)? limits = null)
    {
        auditLimit = Math.Min(limits?.Audit ?? AuditLimit, AuditLimit);
        deliveryLimit = Math.Min(limits?.Deliveries ?? DeliveryLimit, DeliveryLimit);
        instructionLimit = Math.Min(limits?.Instructions ?? InstructionLimit, InstructionLimit);
        correlationLimit = Math.Min(limits?.Correlations ?? CorrelationLimit, CorrelationLimit);
    }

    private sealed record Revision(int Number, int StartAudit, CircuitDesign Design,
        IReadOnlyDictionary<string, int> Slots, IReadOnlyDictionary<int, CompiledProgram> Programs);

    public CircuitDesign? Design => revisions.Count == 0 ? null : revisions[^1].Design;
    public int Pending => machine is null ? 0 : machine.GetStatistics().PendingSpikes;
    public bool Idle => Pending == 0;
    public string? Halted => halted;
    public string? Fault => fault;

    // ---- Build -----------------------------------------------------------------------------------

    /// <summary>
    /// Validates and compiles <paramref name="design"/>. With <paramref name="fresh"/>, or when nothing is built, a new
    /// machine replaces the old one (clean RAM, clock, history). Otherwise the current machine is rebuilt in place:
    /// RAM, inboxes, clock, budgets, audit and the next correlation are kept, and surviving nodes keep their slots.
    /// Nothing changes unless the whole candidate validates.
    /// </summary>
    public BuildResult Apply(CircuitDesign design, bool fresh)
    {
        var errors = new List<BuildError>();
        var compiled = Validate(design, errors);
        if (errors.Count > 0 || compiled is null) return new(false, null, revisions.Count, errors, "invalid");

        if (fresh || machine is null) return BuildFresh(design, compiled);

        if (!Idle) return new(false, null, revisions.Count, [new(null, null, "Messages are still traveling. Finish the round (Step or Play) or reset before rebuilding.")], "busy");
        if (halted is not null) return new(false, null, revisions.Count, [new(null, null, $"The machine stopped: {halted} Reset to continue.")], "halted");
        bool corrective = fault is not null && Changed(Design!, design);

        // Surviving ids keep their slots. New ids get a slot this machine has never used.
        var slots = new Dictionary<string, int>();
        foreach (var n in design.Nodes) if (slotOf.TryGetValue(n.Id, out var s)) slots[n.Id] = s;
        var free = new Queue<int>(Enumerable.Range(0, MaxNodes).Where(s => !usedSlots.Contains(s)));
        foreach (var n in design.Nodes.Where(n => !slots.ContainsKey(n.Id)))
        {
            if (free.Count == 0)
                return new(false, null, revisions.Count, [new(n.Id, null, "Every physical slot of this machine has been used. A fresh build is needed to add this neuron; it clears all memory.")], "slots");
            slots[n.Id] = free.Dequeue();
        }

        var programs = new Dictionary<int, byte[]>();
        foreach (var n in design.Nodes) programs[slots[n.Id]] = compiled[n.Id].Bytecode;
        // Deleted nodes: their slots stay retired and inert for this machine's lifetime.
        foreach (var (id, slot) in slotOf.Where(p => !slots.ContainsKey(p.Key))) programs[slot] = [(byte)OpCode.Halt];
        long now = machine.GetStatistics().CurrentTick;
        var synapses = design.Edges.Select(e => (From: slots[e.From], To: slots[e.To])).OrderBy(e => e.From).ThenBy(e => e.To)
            .Select(e => new SynapseStateSnapshot(e.From, e.To, 1f, now)).ToArray();

        NeuralMachine candidate;
        try { candidate = machine.CreateLocalIntervention(clearState: false, programs: programs, synapses: synapses); }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or FormatException)
        {
            return new(false, null, revisions.Count, [new(null, null, $"The machine refused the rebuild: {e.Message}")], "refused");
        }

        machine = candidate;
        foreach (var s in slots.Values) usedSlots.Add(s);
        if (corrective) fault = null;   // only a real change can fix a fault; rebuilding the same design keeps it
        slotOf = slots;
        AddRevision(design, compiled);
        return new(true, "rebuild", revisions.Count, []);
    }

    /// <summary>Reset execution: a fresh machine for the current design. RAM, queue, clock and history are cleared.</summary>
    public BuildResult Reset() => Design is { } d ? Apply(d, fresh: true) : new(false, null, 0, [new(null, null, "Nothing is built yet.")], "empty");

    /// <summary>
    /// Chooses which neuron receives external input, without rebuilding: programs, RAM and pending edits elsewhere are
    /// untouched. Refused while a round is traveling, so a round never changes its entry point halfway.
    /// </summary>
    public (bool Ok, string? Code, string? Message) SetInput(string nodeId)
    {
        if (machine is null || Design is null) return (false, "empty", "Build the circuit first.");
        if (halted is not null) return (false, "halted", $"The machine stopped: {halted} Reset to continue.");
        if (!Idle) return (false, "busy", "Messages are still traveling. Let the round finish before changing the input.");
        if (!slotOf.ContainsKey(nodeId) || Design.Nodes.All(n => n.Id != nodeId)) return (false, "missing", "That neuron is not part of the running circuit. Rebuild first.");
        revisions[^1] = revisions[^1] with { Design = Design with { Input = nodeId } };
        return (true, null, null);
    }

    /// <summary>
    /// Copies names, positions, watched cells, displays, cell labels and the title from <paramref name="draft"/> onto the
    /// running revision, for the nodes it already has. Programs, wires, the input and all machine state stay as they
    /// are, so this is allowed at any time, also mid-round. Unbuilt nodes and edits in the draft are ignored.
    /// </summary>
    public (bool Ok, string? Code, string? Message) UpdatePresentation(CircuitDesign draft)
    {
        if (machine is null || Design is null) return (false, "empty", "Build the circuit first.");
        if (draft?.Nodes is null || draft.Nodes.Any(n => n is null)) return (false, "invalid", "The design has no usable node list.");
        var byId = draft.Nodes.Where(n => n.Id is not null).GroupBy(n => n.Id).ToDictionary(g => g.Key, g => g.First());
        var current = Design;
        var candidate = current with
        {
            Title = draft.Title ?? current.Title,
            Nodes = current.Nodes.Select(n => byId.TryGetValue(n.Id, out var d)
                ? n with { Name = d.Name, X = d.X, Y = d.Y, Watch = d.Watch, Display = d.Display, Cells = d.Cells } : n).ToArray(),
        };
        var errors = new List<BuildError>();
        Validate(candidate, errors);
        if (errors.Count > 0) return (false, "invalid", errors[0].Message);
        revisions[^1] = revisions[^1] with { Design = candidate };
        return (true, null, null);
    }

    /// <summary>True when programs or wires differ: the only changes that can fix a fault.</summary>
    private static bool Changed(CircuitDesign a, CircuitDesign b) =>
        a.Nodes.Count != b.Nodes.Count || a.Edges.Count != b.Edges.Count
        || a.Nodes.Zip(b.Nodes).Any(p => p.First.Id != p.Second.Id || p.First.Source != p.Second.Source)
        || !a.Edges.Select(e => (e.From, e.To)).OrderBy(e => e).SequenceEqual(b.Edges.Select(e => (e.From, e.To)).OrderBy(e => e));

    private BuildResult BuildFresh(CircuitDesign design, Dictionary<string, CompiledProgram> compiled)
    {
        var m = new NeuralMachine(new SimulationOptions
        {
            NeuronCount = MaxNodes, MemoryBytes = 256, MaximumProgramBytes = CircuitCompiler.MaxProgramBytes,
            InstructionBudget = InstructionBudget, MaximumPendingEvents = MaxQueue, MaximumEventsPerRun = 128,
            MaximumSynapses = MaxNodes * (MaxNodes - 1), MaximumAuditRecords = AuditLimit, DiagnosticAuditProfileVersion = 2,
            SpikeProtocolV2 = true, LocalPlasticityV1 = true, AuditEnabled = true, GeneralizedEditingEnabled = true,
            SelfModificationEnabled = false, StructuralPlasticityEnabled = false, DecayPerTick = 0, ReinforcementPerSpike = 0,
        });
        var slots = design.Nodes.Select((n, i) => (n.Id, Slot: i)).ToDictionary(p => p.Id, p => p.Slot);
        foreach (var n in design.Nodes) m.Core.InstallProgram(slots[n.Id], compiled[n.Id].Bytecode, pinned: true, provenance: "Circuit Designer");
        foreach (var (from, to) in design.Edges.Select(e => (slots[e.From], slots[e.To])).OrderBy(e => e.Item1).ThenBy(e => e.Item2))
            m.Core.Connect(from, to, 1f);
        m.Core.Freeze();

        machine = m;
        revisions.Clear();
        usedSlots.Clear();
        foreach (var s in slots.Values) usedSlots.Add(s);
        slotOf = slots;
        nextCorrelation = 1;
        activeCorrelation = 0;
        eventCursor = 0;
        halted = null;
        fault = null;
        AddRevision(design, compiled);
        return new(true, "fresh", revisions.Count, []);
    }

    private void AddRevision(CircuitDesign design, Dictionary<string, CompiledProgram> compiled) =>
        revisions.Add(new Revision(revisions.Count + 1, machine!.ReadAudit().Count, design, new Dictionary<string, int>(slotOf),
            design.Nodes.ToDictionary(n => slotOf[n.Id], n => compiled[n.Id])));

    /// <summary>Checks the whole design. Returns compiled programs by node id, or null with errors.</summary>
    public static Dictionary<string, CompiledProgram>? Validate(CircuitDesign design, List<BuildError> errors)
    {
        if (design.Version != CircuitDesign.CurrentVersion) errors.Add(new(null, null, $"Unsupported design version {design.Version}."));
        if (design.Nodes is null || design.Edges is null) { errors.Add(new(null, null, "A design needs a node list and an edge list.")); return null; }
        if (design.Nodes.Any(n => n is null) || design.Edges.Any(e => e is null)) { errors.Add(new(null, null, "The node and edge lists cannot contain empty entries.")); return null; }
        if (design.Title is null || design.Title.Length > 80) errors.Add(new(null, null, "Give the circuit a title of at most 80 characters."));
        if (design.Edges.Count > MaxNodes * (MaxNodes - 1)) errors.Add(new(null, null, "Too many wires."));
        if (design.Example is { } ex && (ex.Key is null || ex.Key.Length > 40 || ex.Question is null || ex.Question.Length > 400
            || ex.SuggestedInputs is null || ex.SuggestedInputs.Length > 16 || ex.SuggestedInputs.Any(v => v is < 0 or > 255)
            || ex.Note?.Length > 600 || ex.InputHelp?.Length > 600))
            errors.Add(new(null, null, "The example details are invalid: suggested inputs must be at most 16 bytes from 0 to 255."));
        if (design.Nodes.Count == 0) errors.Add(new(null, null, "Add at least one neuron."));
        if (design.Nodes.Count > MaxNodes) errors.Add(new(null, null, $"A circuit can have at most {MaxNodes} neurons."));
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var n in design.Nodes)
        {
            if (string.IsNullOrWhiteSpace(n.Id) || n.Id.Length > 40) errors.Add(new(null, null, "Every neuron needs a short id."));
            else if (!ids.Add(n.Id)) errors.Add(new(n.Id, null, $"Two neurons share the id '{n.Id}'."));
            if (string.IsNullOrWhiteSpace(n.Name) || n.Name.Length > MaxNameLength) errors.Add(new(n.Id, null, $"Give the neuron a name of 1–{MaxNameLength} characters."));
            if (n.Source is null || n.Source.Length > MaxSourceLength) errors.Add(new(n.Id, null, $"The source must be at most {MaxSourceLength} characters."));
            if (n.Watch is < 0 or > 255) errors.Add(new(n.Id, null, "The watched cell must be between 0 and 255."));
            if (n.Display is not ("lamp" or "number" or "none")) errors.Add(new(n.Id, null, "Unknown display."));
            if (n.Cells is not null && (n.Cells.Count > 256 || n.Cells.Any(c => c.Key is < 0 or > 255 || c.Value is null || c.Value.Length > 40)))
                errors.Add(new(n.Id, null, "Cell labels must name cells 0–255, with at most 40 characters each."));
            if (!double.IsFinite(n.X) || !double.IsFinite(n.Y)) errors.Add(new(n.Id, null, "Invalid position."));
        }
        var seen = new HashSet<(string, string)>();
        foreach (var e in design.Edges)
        {
            if (e.From is null || e.To is null || !ids.Contains(e.From) || !ids.Contains(e.To)) { errors.Add(new(null, null, $"A wire points to a missing neuron ({e.From} → {e.To}).")); continue; }
            if (e.From == e.To) errors.Add(new(e.From, null, "A neuron cannot be wired to itself."));
            else if (!seen.Add((e.From, e.To))) errors.Add(new(e.From, null, "These two neurons are already wired in this direction."));
        }
        if (design.Input is not null && !ids.Contains(design.Input)) errors.Add(new(null, null, "The input points to a missing neuron. Choose a new input."));
        if (errors.Count > 0) return null;

        var compiled = new Dictionary<string, CompiledProgram>();
        foreach (var n in design.Nodes)
            if (CircuitCompiler.Compile(n.Id, n.Source!, errors) is { } c) compiled[n.Id] = c;
        return errors.Count > 0 ? null : compiled;
    }

    // ---- Run -------------------------------------------------------------------------------------

    /// <summary>
    /// Schedules one external byte to the design's input neuron. Refused while a round is still traveling:
    /// a newer correlation would make receivers reject the older round's arrivals.
    /// </summary>
    public (bool Ok, string? Code, string? Message, IReadOnlyList<CircuitEvent> Events) Send(int value)
    {
        if (machine is null || Design is null) return (false, "empty", "Build the circuit first.", []);
        if (halted is not null) return (false, "halted", $"The machine stopped: {halted} Reset to continue.", []);
        if (fault is not null) return (false, "faulted", $"{fault} Change the program or wires and rebuild, or reset execution, before sending another input.", []);
        if (value is < 0 or > 255) return (false, "bad-value", "Send a byte from 0 to 255.", []);
        if (!Idle) return (false, "busy", "The last input is still traveling. Each input is one round; let it finish first.", []);
        if (Design.Input is not { } input || !slotOf.ContainsKey(input)) return (false, "no-input", "Choose which neuron receives the input.", []);
        if (nextCorrelation > correlationLimit) return Halt("correlation", "This machine has used every round number it has.");
        if (Headroom(1) is { } limit) return Halt(limit.Code, limit.Message);

        long now = machine.GetStatistics().CurrentTick;
        int correlation = nextCorrelation;
        bool scheduled;
        try { scheduled = machine.Environment.ScheduleV2(slotOf[input], (byte)value, checked((ushort)correlation), now + 1, now + DeadlineTicks); }
        catch (InvalidOperationException e) { return Halt("schedule", e.Message); }
        if (!scheduled) return (false, "refused", "The machine refused the input.", ReadEvents());
        nextCorrelation++;
        activeCorrelation = correlation;
        return (true, null, null, ReadEvents());
    }

    /// <summary>Advances one logical tick: every packet due now is delivered (or rejected) and every accepted one runs.</summary>
    public (bool Ok, string? Code, string? Message, IReadOnlyList<CircuitEvent> Events) Step()
    {
        if (machine is null) return (false, "empty", "Build the circuit first.", []);
        if (halted is not null) return (false, "halted", $"The machine stopped: {halted} Reset to continue.", []);
        int pending = Pending;
        if (pending == 0) return (true, null, null, []);
        if (Headroom(pending) is { } limit) return Halt(limit.Code, limit.Message);
        try { machine.RunUntil(machine.GetStatistics().CurrentTick + 1); }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException)
        {
            return Halt("machine", e.Message);
        }
        var events = ReadEvents();
        if (events.FirstOrDefault(e => e.Kind == "activation" && e.Fault is not null) is { } faulted)
            fault ??= $"{Design?.Nodes.FirstOrDefault(n => n.Id == faulted.From)?.Name ?? faulted.From} faulted at tick {faulted.Tick}: {faulted.Fault}";
        return (true, null, null, events);
    }

    private (bool, string?, string?, IReadOnlyList<CircuitEvent>) Halt(string code, string message)
    {
        halted = message;
        return (false, code, message, ReadEvents());
    }

    /// <summary>Conservative check that the next tick (or input) fits every lifetime budget, using the engine's own reservation.</summary>
    private (string Code, string Message)? Headroom(int events)
    {
        var s = machine!.GetStatistics();
        int audit = machine.ReadAudit().Count;
        if (audit + (long)events * AuditPerEvent + 16 > auditLimit)
            return ("audit", $"The recording budget is nearly full ({audit:N0} of {auditLimit:N0} rows). Reset starts a new machine.");
        if (s.DeliveredSpikes + events > deliveryLimit)
            return ("deliveries", $"This machine has delivered {s.DeliveredSpikes:N0} of {deliveryLimit:N0} messages in its lifetime. Reset starts a new machine.");
        if (s.ExecutedInstructions + (long)events * InstructionBudget > instructionLimit)
            return ("instructions", $"This machine has run {s.ExecutedInstructions:N0} of {instructionLimit:N0} instructions in its lifetime. Reset starts a new machine.");
        return null;
    }

    public CircuitSnapshot Snapshot()
    {
        if (machine is null || Design is null) return new(false, 0, 0, 0, null, halted, fault, nextCorrelation, [], []);
        var s = machine.GetStatistics();
        var rev = revisions[^1];
        var nodes = Design.Nodes.Select(n =>
        {
            int slot = slotOf[n.Id];
            return new CircuitNodeState(n.Id, slot, rev.Programs[slot].Bytecode.Length, n.Watch,
                n.Watch is int w ? machine.ReadMemory(slot)[w] : null);
        }).ToArray();
        return new(true, rev.Number, s.CurrentTick, s.PendingSpikes, Design.Input, halted, fault, nextCorrelation, nodes,
        [
            new("recording rows", machine.ReadAudit().Count, auditLimit),
            new("deliveries", s.DeliveredSpikes, deliveryLimit),
            new("instructions", s.ExecutedInstructions, instructionLimit),
            new("inputs", nextCorrelation - 1, correlationLimit),
        ]);
    }

    /// <summary>A copy of a node's full RAM right now.</summary>
    public int[] Memory(string nodeId) =>
        machine is not null && slotOf.TryGetValue(nodeId, out var slot) ? machine.ReadMemory(slot).Select(b => (int)b).ToArray() : [];

    // ---- Observe ---------------------------------------------------------------------------------

    /// <summary>Events recorded since the last call (input, queued, accepted, rejected, activation), in audit order.</summary>
    public IReadOnlyList<CircuitEvent> ReadEvents()
    {
        if (machine is null) return [];
        var audit = machine.ReadAudit();
        var list = new List<CircuitEvent>();
        var lastBefore = new Dictionary<int, int>();
        for (int i = eventCursor; i < audit.Count; i++)
        {
            var r = audit[i];
            var rev = RevisionAt(i);
            string Name(int slot) => slot == 255 ? "input" : rev.Slots.FirstOrDefault(p => p.Value == slot).Key ?? $"slot {slot}";
            var d = Fields(r.Detail);
            int corr = d.TryGetValue("correlation", out var c) ? int.Parse(c, CultureInfo.InvariantCulture) : activeCorrelation;
            switch (r.Origin, r.Operation)
            {
                case ("Environment", "input-v2"):
                    list.Add(new(i, r.Tick, "input", "input", Name(r.Target), Int(d, "payload"), corr, rev.Number, DeliveryTick: Long(d, "delivery")));
                    break;
                case ("Neuron", "send-v2"):
                    list.Add(new(i, r.Tick, "queued", Name(r.Actor), Name(r.Target), Int(d, "payload"), corr, rev.Number, DeliveryTick: Long(d, "delivery")));
                    break;
                case ("Substrate", "envelope-v2"):
                    list.Add(new(i, r.Tick, r.Success ? "accepted" : "rejected", Name(r.Actor), Name(r.Target), Int(d, "payload"), corr, rev.Number,
                        Reason: r.Success ? null : RejectReason(audit, i, r, d)));
                    break;
                case ("VM", "local-before"):
                    lastBefore[r.Actor] = i;
                    break;
                case ("VM", "activation"):
                    list.Add(new(i, r.Tick, "activation", Name(r.Actor), null, Int(d, "input"), activeCorrelation, rev.Number,
                        ActivationId: lastBefore.TryGetValue(r.Actor, out var b) ? b : FindBefore(audit, i, r.Actor),
                        Instructions: Int(d, "instructions"), Fault: r.Success ? null : (d.TryGetValue("fault", out var f) && f.Length > 0 ? f : "The VM reported a fault.")));
                    break;
            }
        }
        eventCursor = audit.Count;
        return list;
    }

    /// <summary>
    /// The precise reason for a rejected envelope, but only when the audit and the inbox rules support it.
    /// SpikeInboxV2 accepts one message per source and kind for the newest correlation with a matching deadline.
    /// </summary>
    private static string RejectReason(IReadOnlyList<MachineAuditEntry> audit, int index, MachineAuditEntry row, Dictionary<string, string> d)
    {
        long deadline = Long(d, "deadline") ?? long.MaxValue;
        if (row.Tick > deadline) return "expired: it arrived after the round's deadline";
        string corr = d.GetValueOrDefault("correlation", "");
        for (int j = index - 1; j >= 0; j--)
        {
            var p = audit[j];
            if (p.Operation != "envelope-v2" || !p.Success || p.Target != row.Target) continue;
            var pd = Fields(p.Detail);
            int pc = int.Parse(pd.GetValueOrDefault("correlation", "0"), CultureInfo.InvariantCulture);
            int rc = int.Parse(corr.Length == 0 ? "0" : corr, CultureInfo.InvariantCulture);
            if (pc > rc) return "stale: the receiver has already accepted a newer input";
            if (pc == rc && p.Actor == row.Actor) return "duplicate: this wire already delivered a message for this input";
            if (pc < rc) break;
        }
        return "rejected by the receiver";
    }

    private static int FindBefore(IReadOnlyList<MachineAuditEntry> audit, int from, int actor)
    {
        for (int j = from; j >= 0; j--) if (audit[j].Origin == "VM" && audit[j].Actor == actor && audit[j].Operation == "local-before") return j;
        return -1;
    }

    private Revision RevisionAt(int auditIndex)
    {
        for (int k = revisions.Count - 1; k >= 0; k--) if (revisions[k].StartAudit <= auditIndex) return revisions[k];
        return revisions[0];
    }

    private static Dictionary<string, string> Fields(string detail)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in detail.Split(';'))
        {
            int eq = part.IndexOf('=');
            if (eq > 0) map[part[..eq]] = part[(eq + 1)..];
        }
        return map;
    }

    private static int Int(Dictionary<string, string> d, string key) =>
        d.TryGetValue(key, out var v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : -1;

    private static long? Long(Dictionary<string, string> d, string key) =>
        d.TryGetValue(key, out var v) && long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : null;

    // ---- Inspect ---------------------------------------------------------------------------------

    /// <summary>
    /// Replays the activation whose <c>local-before</c> row is <paramref name="activationId"/>, against the exact program
    /// and source of the revision that was live when it ran. Never executes the machine.
    /// </summary>
    public CircuitTrace? Trace(int activationId)
    {
        if (machine is null) return null;
        var audit = machine.ReadAudit();
        if (activationId < 0 || activationId >= audit.Count) return null;
        var start = audit[activationId];
        if (start.Origin != "VM" || start.Operation != "local-before") return null;
        var rev = RevisionAt(activationId);
        if (!rev.Programs.TryGetValue(start.Actor, out var program)) return null;
        var id = rev.Slots.First(p => p.Value == start.Actor).Key;
        var node = rev.Design.Nodes.First(n => n.Id == id);
        int end = Math.Min(audit.Count, activationId + 2 * InstructionBudget + MaxQueue + 16);
        var rows = new List<MachineAuditEntry>(end - activationId);
        for (int i = activationId; i < end; i++) rows.Add(audit[i]);
        var trace = TraceBuilder.Build(program.Decoder, TraceGlossary.Plain(node.Cells), "activation", start.Actor, rows);
        return new CircuitTrace(trace, id, node.Name, rev.Number, program.Source, program.Lines, program.SourceMapVerified);
    }
}
