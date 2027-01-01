using Anam.Cells;

namespace Anam.Playground.Motion.SixMoves.Patient;

/// <summary>One path for an action or an internal call, with at most one outstanding response.</summary>
internal readonly record struct Correction(byte Context, byte Intent, byte Command);
internal readonly record struct Assessment(int? PredictionError, int IntentError, bool Ready)
{
    public bool Alert { get; init; }
    public Correction? Suggestion { get; init; }
}

internal sealed record PatientState(byte Tolerance, int Patience, NetworkState Network);

internal sealed class Cerebellum
{
    // Sign and magnitude stay in the individual comparators. No ideal command is supplied.
    const int Goal = 0, Prediction = 1, Forward = 2, Procedure = 3, Selector = 4, Confidence = 5, Repair = 6;
    const int Phases = 9;
    const long Charge = 1L << 48;
    readonly object sync = new();
    readonly CellNetwork network;
    public byte Tolerance { get; }
    public bool Idle => network.Tick % Phases == 0;
    internal long Ticket => network.Tick;
    long spent;
    public long Instructions { get { lock (sync) return spent; } }

    readonly int patience;
    public Cerebellum(byte tolerance, int patience)
    {
        this.patience = patience;
        Tolerance = tolerance;
        network = new CellNetwork();
        void Add(byte[] code, int? motor = null) => network.Add(CellKind.Neuron, code, Charge, motor);
        Add(CerebellarPrograms.Comparator(false, tolerance));
        Add(CerebellarPrograms.Comparator(true, tolerance));
        Add(CerebellarPrograms.Forward);
        Add(CerebellarPrograms.Procedure(patience), 0);
        Add(CerebellarPrograms.Selector, 1);
        Add(CerebellarPrograms.Confidence);
        Add(CerebellarPrograms.Repair, 2);
        network.Connect(Goal, Confidence);
        network.Connect(Prediction, Confidence);
        network.Connect(Forward, Prediction);
        network.Connect(Procedure, Selector);
        network.Connect(Procedure, Confidence);
        network.Connect(Selector, Repair);
        network.Connect(Confidence, Repair);
    }

    /// <summary>Ask for a routine. Null requests a new decision. Zero is a valid action.</summary>
    internal byte? Open(byte context, byte intent, bool interrupt = false, bool parallel = false)
    {
        lock (sync)
        {
            Require(0);
            if (spent >= Charge - 256 * Phases && network.Capture().Cells.Any(c => c.Energy < 256 * Phases))
                throw new InvalidOperationException("Insufficient power for a full transaction.");
            Pulse(parallel, new CellInput(Forward, context), new CellInput(Procedure, context),
                new CellInput(Repair, context), new CellInput(Selector, interrupt ? (byte)1 : (byte)0));
            Pulse(parallel, new CellInput(Goal, intent), new CellInput(Procedure, intent), new CellInput(Repair, intent));
            Pulse(parallel);
            var choice = network.Inspect(Selector);
            return choice.Ram[34] == 0 ? null : choice.Motor;
        }
    }

    /// <summary>Copy the actual issued byte, even if a caller overrode the proposed routine.</summary>
    internal byte? Issue(byte command, bool parallel = false)
    {
        lock (sync)
        {
            Require(3);
            Pulse(parallel, new CellInput(Forward, command), new CellInput(Procedure, command));
            Pulse(parallel, new CellInput(Repair, command));
            var latched = network.Inspect(Prediction).Ram;
            return latched[33] != 0 ? latched[34] : null;
        }
    }

    /// <summary>Supply a later observation. Returns observation minus forecast, and intent minus observation.</summary>
    internal Assessment Complete(byte observation, bool parallel = false)
    {
        lock (sync)
        {
            Require(5);
            Pulse(parallel, new CellInput(Goal, observation), new CellInput(Prediction, observation),
                new CellInput(Forward, observation));
            Pulse(parallel);
            Pulse(parallel);
            Pulse(parallel);
            var predicted = network.Inspect(Prediction).Ram;
            var desired = network.Inspect(Goal).Ram;
            var advice = network.Inspect(Repair);
            static int Signed(byte[] ram) => ram[36] == 0 ? ram[35] : -ram[35];
            return new Assessment(predicted[33] == 0 ? null : Signed(predicted),
                Signed(desired), network.Inspect(Procedure).Motor == 1)
            {
                Alert = predicted[37] != 0 || desired[37] != 0,
                Suggestion = advice.Ram[38] == 0 ? null : new Correction(
                    advice.Ram[33], advice.Ram[34], advice.Motor!.Value)
            };
        }
    }

    /// <summary>Drain a missing response without learning a fictitious zero.</summary>
    internal void Cancel(bool parallel = false)
    {
        lock (sync)
        {
            if (network.Tick % Phases == 0) throw new InvalidOperationException("Nothing pending.");
            while (network.Tick % Phases != 0) Pulse(parallel);
        }
    }

    // Only between trials, when nothing is in flight.
    public PatientState Capture()
    {
        lock (sync) { Require(0); return new(Tolerance, patience, network.Capture()); }
    }
    public Cerebellum(PatientState state) : this(state.Tolerance, state.Patience)
    {
        var born = network.Capture();
        if (state.Network.Tick % Phases != 0 || state.Network.Cells.Length != born.Cells.Length ||
            state.Network.Cells.Where((c, i) => !c.Program.SequenceEqual(born.Cells[i].Program)).Any())
            throw new InvalidDataException("Invalid cerebellar state.");
        network = CellNetwork.Restore(state.Network);
        spent = state.Network.Spent;
    }

    void Require(int phase)
    {
        if (network.Tick % Phases != phase)
            throw new InvalidOperationException("Use Open, Issue, then Complete in order.");
    }

    void Pulse(bool parallel, params CellInput[] inputs)
    {
        var report = network.Step(inputs, parallel);
        spent = report.Spent;
        foreach (var e in report.Events)
            if (e.Kind is "fault" or "overflow")
                throw new InvalidOperationException($"Cerebellar MCU {e.From}: {e.Kind}.");
    }

}
