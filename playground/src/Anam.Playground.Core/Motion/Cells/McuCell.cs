using Anam.Engine;

namespace Anam.Cells;

/// <summary>One programmable device. No reference to a network, remote CPU or remote RAM.</summary>
internal sealed class McuCell
{
    internal const int Fee = 512, Gift = 8192, MailLimit = 256, PortLimit = 255;
    private readonly VirtualMachine cpu = new();
    private readonly LocalHardware hardware;
    private readonly Action<byte> send;
    // Engine.Neuron is the original MCU storage type, even in non-neuronal devices.
    private Neuron state;
    private Neuron? executing;
    private long available, instructions, writes, faults, activations, dropped;
    private bool canSpawn;
    internal bool FixedWiring, Ambient;
    internal byte? Fired { get; private set; }
    internal List<LinkRequest>? Proposals { get; private set; }
    internal byte Actuator { get; private set; }
    private readonly Queue<Packet> inbox = new();
    private byte? modulation;
    private readonly List<int> wires = [];
    private readonly HashSet<int> sent = [], linked = [];
    internal int Id { get; }
    internal CellKind Kind { get; }
    internal int? Parent { get; }
    internal int? MotorPort { get; }
    private byte? motor;
    internal bool Retired { get; private set; }
    internal long Energy { get; private set; }
    internal int Ports => wires.Count;
    internal int FreeInbox => MailLimit - inbox.Count;
    internal bool Temporary { get; set; }
    internal IReadOnlyList<int> Peers => wires;
    internal List<CellEvent> Output { get; } = [];
    internal (CellKind Kind, byte[] Code)? Child { get; private set; }
    internal long Cost { get; private set; }

    internal McuCell(int id, CellKind kind, int? parent, byte[] program, long energy, int? motorPort)
    {
        if (!Enum.IsDefined(kind) || energy < 0 || motorPort < 0 || motorPort != null && kind != CellKind.Neuron)
            throw new ArgumentException("Invalid cell kind, energy or motor port");
        ArgumentNullException.ThrowIfNull(program);
        if (program.Length is 0 or > 256) throw new ArgumentException("Program must fit 1..256 bytes");
        new BytecodeVerifier().Verify(program);
        Id = id;
        Kind = kind;
        Parent = parent;
        Energy = energy;
        MotorPort = motorPort;
        motor = motorPort.HasValue ? (byte)0 : null;
        state = new Neuron(id, 256);
        state.Install(program, false, 0);
        send = Send;
        hardware = new LocalHardware
        {
            AllowCommit = true, MaximumProgramBytes = 256,
            ReserveAudit = static () => { }, Audit = static (_, _, _, _, _, _, _) => { },
            Recruit = Recruit, Link = Link
        };
    }

    internal McuCell(CellState s) : this(s.Id, s.Kind, s.Parent, s.Program, s.Energy, s.MotorPort)
    {
        if (s.Ram.Length != 256 || s.Ports.Length > PortLimit || s.Inbox.Length > MailLimit ||
            s.Candidate is { Length: 0 or > 256 } || s.Saved is { Length: 0 or > 256 } ||
            s.Motor.HasValue != s.MotorPort.HasValue || s.Retired && (Energy != 0 || s.Inbox.Length != 0 ||
            s.Ports.Any(p=>p!=-1) || s.Modulation.HasValue || s.Motor > 0) ||
            s.Instructions < 0 || s.Writes < 0 || s.Faults < 0 || s.Activations < 0 || s.Dropped < 0 ||
            s.Faults > s.Activations || s.Writes > s.Instructions)
            throw new InvalidDataException("Invalid MCU image");
        if (s.Saved != null) new BytecodeVerifier().Verify(s.Saved);
        s.Ram.CopyTo(state.Memory, 0);
        state.Candidate = s.Candidate?.ToArray();
        state.SavedProgram = s.Saved?.ToArray();
        wires.AddRange(s.Ports);
        foreach (var m in s.Inbox)
        {
            if (m.Sender is int source ? source < 0 || m.Port != source % 255 : m.Port >= Ports || wires[m.Port] < 0) throw new InvalidDataException("Stale packet");
            inbox.Enqueue(m);
        }
        Retired = s.Retired;
        modulation = s.Modulation;
        motor = s.Motor;
        instructions = s.Instructions;
        writes = s.Writes;
        faults = s.Faults;
        activations = s.Activations;
        dropped = s.Dropped;
    }

    internal CellState Capture() => new(Id, Kind, Parent, MotorPort, motor, Energy, Retired,
        state.Memory.ToArray(), state.Program.ToArray(), state.Candidate?.ToArray(), state.SavedProgram?.ToArray(),
        wires.ToArray(), instructions, writes, faults, activations, inbox.ToArray(), modulation, dropped);

    internal void Attach(int id) => wires.Add(id);
    internal void Detach(int id)
    {
        int index = wires.IndexOf(id);
        if (index < 0) throw new InvalidDataException("Broken connection");
        wires[index] = -1; // Never silently redirect a local address.
        int n = inbox.Count;
        for (int i = 0; i < n; i++)
        {
            var p = inbox.Dequeue();
            if (p.Sender == null && p.Port == index) dropped++; else inbox.Enqueue(p);
        }
    }

    internal void Retire()
    {
        if (Energy != 0) throw new InvalidOperationException("Powered device");
        Retired = true;
        if (motor.HasValue) motor = 0;
        inbox.Clear();
        modulation = null;
        wires.Clear();
    }

    internal void Credit(long value) => Energy = checked(Energy + value);
    internal bool Deliver(int source, byte value)
    {
        int port = wires.IndexOf(source);
        if (port < 0) throw new InvalidOperationException("No receiving port");
        if (inbox.Count == MailLimit) { dropped++; return false; }
        inbox.Enqueue(new Packet((byte)port, value));
        return true;
    }

    internal bool ReceiveSpike(int source, byte value)
    {
        if (inbox.Count == MailLimit) { dropped++; return false; }
        inbox.Enqueue(new Packet((byte)(source % 255), value) { Sender=source });
        return true;
    }

    internal int PurgeSpike(int source)
    {
        int n=inbox.Count, removed=0;
        for(int i=0;i<n;i++)
        {
            var p=inbox.Dequeue();
            if(p.Sender==source) removed++;
            else inbox.Enqueue(p);
        }
        dropped+=removed;
        return removed;
    }

    internal void Modulate(byte value) => modulation = (byte)Math.Min(255, (modulation ?? 0) + value);

    // Every callback acts only on this MCU or appends an outbound intent.
    private void Send(byte value)
    {
        void Post(int peer, string channel)
        {
            if (peer >= 0 && sent.Add(peer)) Output.Add(new(Id, peer, channel, value));
        }
        if (Kind == CellKind.Modulator)
        {
            foreach (int peer in wires) Post(peer, "modulation");
        }
        else
        {
            byte port = executing!.Memory[Io.Destination];
            if (Kind==CellKind.Neuron && !FixedWiring && value!=0 &&
                (Ambient || port==Io.Broadcast || (port==0 && Ports==0)))
                Fired ??= value;
            if (port < Ports) Post(wires[port], "signal");
        }
    }

    private bool Link(int pc, byte port, byte amount)
    {
        if (Kind==CellKind.Neuron && !FixedWiring)
        {
            byte[] ram=executing!.Memory;
            byte mode=ram[Io.Destination];
            // The common case names another MCU in the same 256-address bank.
            // Extended form can name every device in the 1M-address space.
            int targetId=mode switch
            {
                Io.MotorLink=>port,
                Io.ExtendedTarget=>port | (ram[Io.TargetMid]<<8) | (ram[Io.TargetHigh]<<16),
                _=>(Id & ~255) | port
            };
            (Proposals??=[]).Add(new(targetId,amount,mode==Io.MotorLink));
            return true;
        }
        if (port >= Ports || wires[port] < 0 || amount == 0 || linked.Contains(port)) return false;
        int target = wires[port];
        switch (Kind)
        {
            case CellKind.Astrocyte when available >= amount:
                available -= amount;
                Output.Add(new(Id, target, "energy", amount));
                break;
            case CellKind.Microglia:
                Output.Add(new(Id, target, "retire", 0));
                break;
            default:
                return false;
        }
        linked.Add(port);
        return true;
    }

    private byte Recruit(byte[] program)
    {
        var kind = (CellKind)executing!.Memory[Io.ChildKind];
        if (!canSpawn || Child.HasValue || !Enum.IsDefined(kind) || Ports >= PortLimit ||
            available < Fee + Gift) return byte.MaxValue;
        // The VM verified the candidate before this callback. Freeze it at RECRUIT.
        Child = (kind, program.ToArray());
        available -= Fee + Gift;
        return (byte)Ports;
    }

    internal void Execute(long tick, int limit, CellInput? input, bool[] empty, bool birthSlot)
    {
        Fired=null; Proposals?.Clear(); Actuator=0;
        Cost = 0;
        Child = null;
        Output.Clear();
        if (MotorPort.HasValue) motor = 0;
        if (Retired || Energy == 0) { modulation = null; return; }

        sent.Clear();
        linked.Clear();
        canSpawn = birthSlot;
        int budget = (int)Math.Min(limit, Energy);
        available = Energy - budget;
        bool queued = input == null && inbox.Count > 0;
        Packet packet = queued ? inbox.Dequeue() : new(255, input?.Value ?? 0);
        SpikeKind kind = input?.Feedback == true ? SpikeKind.Feedback : SpikeKind.Data;

        // A fault rolls back RAM, edits, transfers, motor commands and births together.
        executing = state.DeepClone();
        byte[] ram = executing.Memory;
        Array.Clear(ram, 0, Io.Private);
        ram[Io.Kind] = ram[Io.ChildKind] = (byte)Kind;
        ram[Io.HasInput] = (byte)(input.HasValue || queued ? 1 : 0);
        ram[Io.Source] = packet.Port;
        ram[Io.HasModulation] = (byte)(modulation.HasValue ? 1 : 0);
        ram[Io.Modulation] = modulation ?? 0;
        modulation = null;
        ram[Io.PortCount] = (byte)Ports;
        int level = (int)Math.Min(ushort.MaxValue, Energy);
        ram[Io.ChargeLow] = (byte)level;
        ram[Io.ChargeHigh] = (byte)(level >> 8);
        for (int i = 0; i < Math.Min(Ports, Io.Private - Io.NeighbourStatus); i++)
            ram[Io.NeighbourStatus + i] = wires[i] < 0 ? (byte)0 : empty[wires[i]] ? (byte)1 : (byte)2;

        var result = cpu.Execute(executing, packet.Value, budget, send, kind, true, hardware,
            new SpikeEnvelopeV2(2, packet.Port, 0, packet.Value, kind,
                packet.Sender is int origin ? (ushort)(1 + origin / 255) : (ushort)0, tick));
        activations++;
        instructions += result.Instructions;
        Cost = result.Instructions;
        if (result.Faulted)
        {
            Child = null;
            Output.Clear();
            Fired=null; Proposals?.Clear();
            faults++;
            Energy -= Cost;
            Output.Add(new(Id, Id, "fault", Cost));
        }
        else
        {
            if (Child.HasValue) Cost += Fee;
            Energy = available + (budget - result.Instructions);
            Actuator=ram[Io.Motor];
            state = executing;
            state.MarkActive(tick);
            if (MotorPort.HasValue) motor = ram[Io.Motor];
            writes += result.ProgramWrites;
            if (result.ProgramWrites > 0) Output.Add(new(Id, Id, "write", result.ProgramWrites));
        }
        executing = null;
    }
}
