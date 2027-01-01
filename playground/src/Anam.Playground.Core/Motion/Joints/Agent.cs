using System.Text.Json;
using Anam.Cells;
using Anam.Engine;
using Anam.Playground.Motion.SixMoves;

namespace Anam.Playground.Motion.Joints;

// One learner per joint: M10 alone in ANAM-037, M10 and M11 in ANAM-038. They run the same firmware and are
// not connected. One more cell per joint relays an independent random byte.
internal sealed class Agent
{
    readonly int[][] sites;
    readonly int units;
    readonly CellNetwork net;
    Agent(CellNetwork n, int[][] s) { net = n; sites = s; units = s.Length; }

    internal static Agent Create(byte[] birth, bool revert)
    {
        var n = new CellNetwork(instructionBudget: 64, fixedWiring: true);
        var sites = new int[birth.Length / 2][];
        for (int k = 0; k < sites.Length; k++)
        {
            var (code, s) = Firmware.Build(birth[2 * k], birth[2 * k + 1], revert ? Variant.A : Variant.D);
            sites[k] = s;
            n.Add(CellKind.Neuron, code, 1L << 40, k);
        }
        for (int k = 0; k < sites.Length; k++)
        {
            n.Add(CellKind.Neuron, new BytecodeAssembler().Assemble(
                "LDR R1 4\nJZ R1 end\nREAD R0\nSEND R0\nend: HALT", 256), 1L << 40);
            n.Connect(k, k + sites.Length);
        }
        return new(n, sites);
    }

    void Step(CellInput[] input)
    {
        foreach (var e in net.Step(input).Events)
            if (e.Kind is "fault" or "overflow") throw new InvalidDataException("VM " + e.Kind);
    }
    internal void Random(params byte[] fresh) { Step(fresh.Select((b, k) => new CellInput(units + k, b)).ToArray()); Step([]); }
    internal byte[] Act(int cue)
    {
        Step(Enumerable.Range(0, units).Select(k => new CellInput(k, (byte)(255 * cue))).ToArray());
        return Enumerable.Range(0, units).Select(k => net.Inspect(k).Motor ?? throw new InvalidDataException("No command")).ToArray();
    }
    // null means that the neuron gets no feedback in this trial.
    internal void Reward(params bool?[] heard)
    {
        var input = heard.Select((b, k) => (b, k)).Where(x => x.b != null).Select(x => new CellInput(x.k, x.b == true ? (byte)1 : (byte)0, Feedback: true)).ToArray();
        if (input.Length > 0) Step(input);
    }

    internal string Image() => JsonSerializer.Serialize(net.Capture());
    internal Agent Copy() => new(CellNetwork.Restore(JsonSerializer.Deserialize<NetworkState>(Image())!), sites);
    internal bool Pending(int k) => net.Inspect(k).Ram[Firmware.Pending] != 0;
    internal int Lead(int k) => net.Inspect(k).Ram[35];
    internal (int Cue, byte Old) Test(int k) { var ram = net.Inspect(k).Ram; return (ram[Firmware.Cue], ram[Firmware.Displaced]); }
    internal byte Current(int k, int cue) => net.Inspect(k).Program[sites[k][cue]];
    // Two bytes per joint: cue 0, cue 1.
    internal byte[] Commands() => Enumerable.Range(0, 2 * units).Select(i => Current(i / 2, i % 2)).ToArray();
    internal string Program() => string.Concat(Enumerable.Range(0, units).Select(k => Convert.ToHexString(net.Inspect(k).Program)));

    // Exam copy with every change still under test put back to its stored byte.
    internal Agent Accepted()
    {
        var s = JsonSerializer.Deserialize<NetworkState>(Image())!;
        var cells = s.Cells.ToArray();
        for (int k = 0; k < units; k++)
        {
            var ram = cells[k].Ram.ToArray();
            if (ram[Firmware.Pending] == 0) continue;
            var program = cells[k].Program.ToArray();
            program[sites[k][ram[Firmware.Cue]]] = ram[Firmware.Displaced];
            ram[Firmware.Pending] = 0;
            cells[k] = cells[k] with { Program = program, Ram = ram };
        }
        return new(CellNetwork.Restore(s with { Cells = cells }), sites);
    }
}
