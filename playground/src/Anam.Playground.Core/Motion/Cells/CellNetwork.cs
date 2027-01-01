namespace Anam.Cells;

/// <summary>A deterministic backplane. It has no bytecode, sensor interpretation or learning rule.</summary>
public sealed class CellNetwork
{
    public const int MaximumCells = 1_000_000;
    private readonly List<McuCell> cells = [];
    private readonly HashSet<int> motors = [];
    private readonly object gate = new();
    private readonly int capacity, budget;
    private long tick, supplied, spent;
    private readonly SynapticMedium medium = new();
    public long Tick { get { lock (gate) return tick; } }
    public int Count { get { lock (gate) return cells.Count; } }

    public CellNetwork(int capacity = MaximumCells, int instructionBudget = 256, bool fixedWiring = false)
    {
        if (capacity is < 1 or > MaximumCells) throw new ArgumentOutOfRangeException(nameof(capacity));
        if (instructionBudget is < 1 or > 256) throw new ArgumentOutOfRangeException(nameof(instructionBudget));
        medium.FixedWiring=fixedWiring;
        this.capacity = capacity;
        budget = instructionBudget;
    }

    private McuCell At(int id) => (uint)id < cells.Count ? cells[id] :
        throw new ArgumentOutOfRangeException(nameof(id));

    public int Add(CellKind kind, byte[] program, long energy, int? motor = null)
    {
        lock (gate)
        {
            if (tick != 0 || cells.Count >= capacity) throw new InvalidOperationException("Founders are sealed or full");
            var cell = new McuCell(cells.Count, kind, null, program, energy, motor);
            var total = checked(supplied + energy);
            if (motor is int m && (m<medium.MotorCount || !motors.Add(m))) throw new ArgumentException("Motor is already wired");
            cells.Add(cell);
            supplied = total;
            return cell.Id;
        }
    }

    public void Connect(int a, int b)
    {
        lock (gate)
        {
            if (tick != 0) throw new InvalidOperationException("Founder topology is sealed");
            var x = At(a);
            var y = At(b);
            if (a == b || x.Peers.Contains(b) || x.Ports >= McuCell.PortLimit || y.Ports >= McuCell.PortLimit)
                throw new ArgumentException("Expected two distinct unwired ports");
            x.Attach(b);
            y.Attach(a);
        }
    }

    /// <summary>Expose unowned motor endpoints and optionally let physical sends
    /// also radiate. No host method assigns an endpoint or creates a synapse.</summary>
    public void OpenSynapses(int motorCount=0, bool ambient=false)
    {
        lock(gate)
        {
            if(motors.Any(m=>m<motorCount)) throw new InvalidOperationException("Reserved physical motor");
            medium.Open(motorCount,ambient);
        }
    }

    public int? Driver(int motor) { lock(gate)return medium.Driver(motor); }
    public byte MotorSignal(int motor)
    {
        lock(gate)return medium.Signal(motor);
    }
    public SynapseState[] Synapses { get { lock(gate)return medium.Edges(); } }
    public CellState Inspect(int id) { lock (gate) return At(id).Capture(); }
    public NetworkState Capture()
    {
        lock(gate)
        {
            var snapshot=medium.Capture();
            NetworkState image=new(snapshot==null?1:3, capacity, budget, tick, supplied, spent, cells.Select(c=>c.Capture()).ToArray());
            return image with { Synaptic=snapshot };
        }
    }

    public static CellNetwork Restore(NetworkState image)
    {
        if (image.Version != (image.Synaptic==null?1:3) || image.Tick < 0 || image.Spent < 0 || image.Supplied < image.Spent ||
            image.Cells.Length > image.Capacity) throw new InvalidDataException("Invalid checkpoint");
        var net = new CellNetwork(image.Capacity, image.InstructionBudget)
        { tick = image.Tick, supplied = image.Supplied, spent = image.Spent };
        long usage = 0;
        foreach (var s in image.Cells)
        {
            if (s.Id != net.cells.Count || s.Parent < 0 || s.Parent >= s.Id ||
                s.MotorPort is int m && !net.motors.Add(m) || s.Activations > image.Tick ||
                s.Instructions < s.Activations || s.Instructions > 0 && (s.Instructions-1) / image.InstructionBudget >= s.Activations ||
                s.Parent.HasValue && (s.MotorPort.HasValue || image.Tick == 0))
                throw new InvalidDataException("Invalid identity or counters");
            usage = checked(usage + s.Instructions + (s.Parent != null ? McuCell.Fee : 0));
            net.cells.Add(new McuCell(s));
        }
        foreach (var cell in net.cells)
        {
            var peers = new HashSet<int>();
            foreach (int id in cell.Peers)
            {
                if (id == -1) continue;
                if ((uint)id >= net.cells.Count || id == cell.Id || !peers.Add(id) ||
                    !net.cells[id].Peers.Contains(cell.Id)) throw new InvalidDataException("Invalid wire");
            }
        }
        if (usage != net.spent || net.cells.Sum(c=>c.Energy) != net.supplied - usage)
            throw new InvalidDataException("Energy mismatch");
        net.medium.Restore(image,net.cells,net.motors);
        return net;
    }

    /// <summary>One synchronous tick. Cells can run in parallel. Publication order is always by stable address.</summary>
    public TickReport Step(CellInput[]? inputs = null, bool parallel = false)
    {
        lock (gate)
        {
            int n = cells.Count;
            if (n == 0) throw new InvalidOperationException("Missing founders");
            long next = checked(tick + 1);
            // Validate the entire input vector before charging a single device.
            var incoming = new CellInput?[n];
            long total = supplied;
            foreach (var input in inputs ?? [])
            {
                var cell = At(input.Target);
                if (cell.Retired || incoming[cell.Id].HasValue || input.Feedback && input.Value > 1 ||
                    input.Fuel < 0 || input.Fuel > 0 && cell.Kind != CellKind.Astrocyte)
                    throw new ArgumentException("Invalid or duplicate cell input");
                incoming[cell.Id] = input;
                total = checked(total + input.Fuel);
            }
            var events = new List<CellEvent>();
            var empty = new bool[n];
            for (int i = 0; i < n; i++)
            {
                if (incoming[i] is CellInput e)
                {
                    if (e.Fuel > 0) { cells[i].Credit(e.Fuel); events.Add(new(-1,i,"energy",e.Fuel)); }
                    events.Add(new(-1,i,e.Feedback ? "feedback" : "input",e.Value));
                }
                empty[i] = cells[i].Energy == 0;
            }
            supplied = total;
            // Under saturation, use rotating reservations so RECRUIT can return an honest
            // result before publication, independent of thread scheduling.
            int first = (int)(tick % n);
            int free = capacity - n;
            void Run(int i)
            {
                var cell=cells[i];
                cell.FixedWiring=medium.FixedWiring;
                cell.Ambient=medium.Ambient;
                cell.Execute(next, budget, incoming[i], empty, (i - first + n) % n < free);
            }
            if (parallel) Parallel.For(0, n, Run);
            else for (int i = 0; i < n; i++) Run(i);

            // Barrier. No CPU is executing from here until the following tick.
            if(!medium.FixedWiring)medium.Drain(cells,events);
            var retire = new List<CellEvent>();
            for (int i = 0; i < n; i++)
            {
                var c = cells[i];
                spent += c.Cost;
                foreach (var message in c.Output)
                {
                    var dest = cells[message.To];
                    switch (message.Kind)
                    {
                        case "energy": dest.Credit(message.Value); break;
                        case "modulation": dest.Modulate((byte)message.Value); break;
                        case "signal":
                            // Preserve the synchronous event order for uncontested
                            // point-to-point buses. Drain already served older grants.
                            if (!medium.FixedWiring && (medium.Ambient || dest.FreeInbox==0))
                            {
                                medium.Offer(message, false, c.Temporary, events);
                                continue;
                            }
                            if (!dest.Deliver(i, (byte)message.Value))
                            {
                                events.Add(message with { Kind = "overflow" });
                                continue;
                            }
                            break;
                        case "retire": retire.Add(message); continue;
                    }
                    events.Add(message);
                }
                if (c.Child is { } birth)
                {
                    var child = new McuCell(cells.Count, birth.Kind, i, birth.Code, McuCell.Gift, null);
                    c.Attach(child.Id);
                    child.Attach(i);
                    cells.Add(child);
                    events.Add(new(i, child.Id, "birth", McuCell.Gift));
                }
            }
            // An energy transfer in the same tick takes precedence over disconnection.
            foreach (var request in retire)
            {
                var dest = cells[request.To];
                if (!empty[dest.Id] || dest.Retired || dest.Energy != 0) continue;
                foreach (int peer in dest.Peers) if (peer >= 0) cells[peer].Detach(dest.Id);
                dest.Retire();
                events.Add(request);
            }
            medium.Publish(cells,n,events);
            tick = next;
            long stored = cells.Sum(c=>c.Energy);
            if (stored != supplied - spent) throw new InvalidOperationException("Energy not conserved");
            return new(tick, spent, stored, cells.Count, events.ToArray());
        }
    }
}
