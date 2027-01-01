using System.Text.Json;
using Anam.Cells;
using Anam.Engine;

namespace Anam.Playground.Motion.SixMoves;

// A patient memory, confirming handover. B no memory. C library rule. D neurons hear nothing
// while memory acts. E neurons hear everything. F one memory context for all places.
// G no memory, own neurons for every pair of places.
internal enum Arm { A, B, C, D, E, F, G }

// Cells 0-3 learn the commands of M8-M11 with the unchanged 039b firmware, two commands each.
// Cells 4-7 relay independent random bytes. Learners are not connected.
internal sealed class Joints
{
    internal const int Units = 4;
    readonly int[][] sites;
    CellNetwork net;
    Joints(CellNetwork n, int[][] s) { net = n; sites = s; }

    internal static Joints Create(byte[] birth)
    {
        var n = new CellNetwork(instructionBudget: 64, fixedWiring: true);
        var sites = new int[Units][];
        for (int k = 0; k < Units; k++)
        {
            var (code, s) = ProtectedFirmware.Build(birth[2 * k], birth[2 * k + 1]);
            sites[k] = s;
            n.Add(CellKind.Neuron, code, 1L << 40, k);
        }
        for (int k = 0; k < Units; k++)
        {
            n.Add(CellKind.Neuron, new BytecodeAssembler().Assemble(
                "LDR R1 4\nJZ R1 end\nREAD R0\nSEND R0\nend: HALT", 256), 1L << 40);
            n.Connect(k, k + Units);
        }
        return new(n, sites);
    }

    void Step(params CellInput[] input)
    {
        foreach (var e in net.Step(input).Events)
            if (e.Kind is "fault" or "overflow") throw new InvalidDataException("VM " + e.Kind);
    }
    internal void Random(byte[] fresh)
    {
        Step(Enumerable.Range(0, Units).Select(k => new CellInput(Units + k, fresh[k])).ToArray());
        Step();
    }
    internal byte[] Act(int input)
    {
        Step(Enumerable.Range(0, Units).Select(k => new CellInput(k, (byte)(255 * input))).ToArray());
        return Enumerable.Range(0, Units).Select(k => net.Inspect(k).Motor!.Value).ToArray();
    }
    // null: this arm gets no feedback in this trial.
    internal void Feedback(bool?[] arms)
    {
        var input = Enumerable.Range(0, Units).Where(k => arms[k / 2] != null)
            .Select(k => new CellInput(k, arms[k / 2]!.Value ? (byte)1 : (byte)0, Feedback: true)).ToArray();
        if (input.Length > 0) Step(input);
    }

    internal string Image() => JsonSerializer.Serialize(net.Capture());
    internal NetworkState Capture() => net.Capture();
    // The editable positions are the same in every build of the program.
    internal static Joints Restore(NetworkState image) => new(CellNetwork.Restore(image), Enumerable.Range(0, Units).Select(_ => ProtectedFirmware.Build(0, 0).Sites).ToArray());
    internal Joints Copy() => new(CellNetwork.Restore(JsonSerializer.Deserialize<NetworkState>(Image())!), sites);
    internal bool Pending(int k) => net.Inspect(k).Ram[Firmware.Pending] != 0;
    internal string Programs() => string.Concat(Enumerable.Range(0, Units).Select(k => Convert.ToHexString(net.Inspect(k).Program)));
    // Two bytes per neuron, input 0 and input 1. Changes still under test count as their stored byte.
    internal byte[] Accepted() => Enumerable.Range(0, 2 * Units).Select(i =>
    {
        var c = net.Inspect(i / 2);
        return c.Ram[Firmware.Pending] != 0 && c.Ram[Firmware.Cue] == i % 2 ? c.Ram[Firmware.Displaced] : c.Program[sites[i / 2][i % 2]];
    }).ToArray();
}

// Marks: 1 hit, 2 left at place, 4 right at place, 8 left by memory, 16 right by memory, 32 left read as success, 64 right read as success.
internal readonly record struct Trial(byte[] Command, byte Marks, bool Fell);

// The whole machine, enough to resume training, not only to answer.
internal sealed record AgentImage(NetworkState[] Joints, Patient.PatientState[]? Memory);

internal sealed class Agent
{
    readonly Arm arm;
    Joints[] joints;               // one group, or one per pair in G
    Patient.Cerebellum[]? memory;  // x and y of the left hand, x and y of the right hand

    internal Agent(Arm arm, byte[] birth)
    {
        this.arm = arm;
        joints = Enumerable.Range(0, arm == Arm.G ? 3 : 1).Select(g => Joints.Create(birth[(8 * g)..(8 * g + 8)])).ToArray();
        if (arm is not (Arm.B or Arm.G))
            memory = Enumerable.Range(0, 4).Select(_ => new Patient.Cerebellum(Body.Tolerance, arm == Arm.C ? 0 : 7)).ToArray();
    }
    Agent(Arm a, Joints[] j, Patient.Cerebellum[]? m) { arm = a; joints = j; memory = m; }

    internal Joints Group(int place) => joints[arm == Arm.G ? place / 2 : 0];
    byte Context(int place) => arm == Arm.F ? (byte)0 : (byte)place;
    static byte Intent(int place, int path) { var g = Body.Goals[place].Arm(path / 2); return path % 2 == 0 ? g.X : g.Y; }

    // Reading of one hand: a missed success is seen 40 cm away in both axes, a lucky miss exactly at the place.
    static (byte X, byte Y) Read((byte X, byte Y) hand, bool there, bool seen, (byte, byte) goal)
    {
        static byte Far(byte v) => (byte)(v >= 128 ? v - 40 : v + 40);
        return there == seen ? hand : seen ? goal : (Far(hand.X), Far(hand.Y));
    }

    // hear(arm, there) says whether the reading of that hand looks like a success.
    internal Trial Step(int place, byte[] fresh, Func<int, bool, bool> hear)
    {
        var group = Group(place);
        group.Random(fresh);
        byte[] own = group.Act(place & 1), c = [.. own];
        bool[] recalled = new bool[2];
        if (memory != null)
            for (int a = 0; a < 2; a++)
            {
                byte? x = memory[2 * a].Open(Context(place), Intent(place, 2 * a)), y = memory[2 * a + 1].Open(Context(place), Intent(place, 2 * a + 1));
                if (x is byte p && y is byte q) (recalled[a], c[2 * a], c[2 * a + 1]) = (true, p, q);
                memory[2 * a].Issue(c[2 * a]);
                memory[2 * a + 1].Issue(c[2 * a + 1]);
            }
        var (hands, fell) = Body.Play(new(c[0], c[1], c[2], c[3]));
        int marks = Body.Hit(hands, place) ? 1 : 0;
        var signal = new bool?[2];
        for (int a = 0; a < 2; a++)
        {
            bool there = Body.At(hands.Arm(a), a, place);
            var read = Read(hands.Arm(a), there, hear(a, there), Body.Goals[place].Arm(a));
            bool seen;
            if (memory == null) seen = Body.At(read, a, place);
            else
            {
                int ex = memory[2 * a].Complete(read.X).IntentError, ey = memory[2 * a + 1].Complete(read.Y).IntentError;
                seen = Math.Abs(ex) <= Body.Tolerance && Math.Abs(ey) <= Body.Tolerance;
            }
            bool same = own[2 * a] == c[2 * a] && own[2 * a + 1] == c[2 * a + 1];
            bool told = !recalled[a] || arm == Arm.E || arm != Arm.D && same && seen;
            signal[a] = told ? seen : null;
            marks |= (there ? 2 << a : 0) | (recalled[a] ? 8 << a : 0) | (seen ? 32 << a : 0);
        }
        group.Feedback(signal);
        return new(c, (byte)marks, fell);
    }

    // The joints' own stored commands for a place. Memory is not asked. Both inputs of a pair of places share one position.
    internal byte[] JointAnswer(int place)
    {
        byte[] stored = Group(place).Accepted();
        return Enumerable.Range(0, 4).Select(k => stored[2 * k + (place & 1)]).ToArray();
    }

    // What the agent would do for a place without learning. Bits of Source: 1 left, 2 right from memory.
    internal (byte[] Command, int Source) Answer(int place)
    {
        byte[] c = JointAnswer(place);
        int source = 0;
        if (memory != null)
        {
            var copy = CopyMemory(memory);
            for (int a = 0; a < 2; a++)
                if (copy[2 * a].Open(Context(place), Intent(place, 2 * a)) is byte p && copy[2 * a + 1].Open(Context(place), Intent(place, 2 * a + 1)) is byte q)
                    (c[2 * a], c[2 * a + 1], source) = (p, q, source | 1 << a);
        }
        return (c, source);
    }

    static string Save(Patient.Cerebellum[] m) => JsonSerializer.Serialize(m.Select(p => p.Capture()).ToArray());
    static Patient.Cerebellum[] CopyMemory(Patient.Cerebellum[] m) =>
        JsonSerializer.Deserialize<Patient.PatientState[]>(Save(m))!.Select(s => new Patient.Cerebellum(s)).ToArray();
    internal string Image() => string.Concat(joints.Select(j => j.Image())) + (memory == null ? "" : Save(memory));
    internal AgentImage Capture() => new(joints.Select(j => j.Capture()).ToArray(), memory?.Select(p => p.Capture()).ToArray());
    internal static Agent Restore(Arm arm, AgentImage image) => new(arm, image.Joints.Select(Joints.Restore).ToArray(), image.Memory?.Select(s => new Patient.Cerebellum(s)).ToArray());
    internal string Programs() => string.Concat(joints.Select(j => j.Programs()));
    internal Agent Copy() => new(arm, joints.Select(j => j.Copy()).ToArray(), memory == null ? null : CopyMemory(memory));
}
