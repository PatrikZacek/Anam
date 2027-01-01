namespace Anam.Cells;

/// <summary>Immutable hardware class. Firmware and memory belong to one physical address.</summary>
public enum CellKind : byte { Neuron, Astrocyte, Microglia, Modulator }

/// <summary>Target is a network ID. Fuel is accepted only at a living astrocyte port.</summary>
public readonly record struct CellInput(int Target, byte Value, bool Feedback = false, long Fuel = 0);
public readonly record struct Packet(byte Port, byte Value)
{
    // Null means the old physical-port namespace. Dynamic addresses are
    // exposed by SOURCE (low) and CORR (high) without truncating cell IDs.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? Sender { get; init; }
}
public readonly record struct CellEvent(int From, int To, string Kind, long Value);
public sealed record TickReport(long Tick, long Spent, long Stored, int Population, CellEvent[] Events);

/// <summary>Detached data only. Mutating a snapshot cannot edit a running MCU.</summary>
public sealed record CellState(
    int Id, CellKind Kind, int? Parent, int? MotorPort, byte? Motor, long Energy, bool Retired,
    byte[] Ram, byte[] Program, byte[]? Candidate, byte[]? Saved, int[] Ports,
    long Instructions, long Writes, long Faults, long Activations, Packet[] Inbox,
    byte? Modulation, long Dropped);

public sealed partial record NetworkState(int Version, int Capacity, int InstructionBudget, long Tick,
    long Supplied, long Spent, CellState[] Cells);

/// <summary>The first 32 bytes are private, per-activation I/O. Bytes 32..255 persist.</summary>
public static class Io
{
    // Routing modes for neuron instructions only. They are values written
    // into Destination, not RAM addresses.
    public const byte ExtendedTarget=253, MotorLink=254, Broadcast=255;
    public const int TargetMid=29, TargetHigh=30;
    public const int Destination=0, Motor=1, ChildKind=2, Kind=3, HasInput=4, Source=5,
        HasModulation=6, Modulation=7, PortCount=8, ChargeLow=9, ChargeHigh=10,
        NeighbourStatus=11, Private=32;
}
