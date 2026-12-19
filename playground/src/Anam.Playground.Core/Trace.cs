using System.Globalization;
using Anam.Engine;
using Anam.L2L;

namespace Anam.Playground;

/// <summary>
/// One line of a neuron's program, decoded from compiled bytecode. <see cref="SourceLine"/> and
/// <see cref="Labels"/> are set only when a verified source map is available (Circuit Designer).
/// </summary>
public sealed record ProgramLine(int Pc, int Length, string Text, bool IsTarget, int? SourceLine = null, string[]? Labels = null);

/// <summary>
/// One executed instruction, as the machine's audit recorded it: the program counter and the register image
/// before the instruction ran. Write fields are set only for instructions that store into RAM.
/// <see cref="RegistersAfter"/> comes from the next recorded instruction. For the last step it is known only when
/// the instruction writes no register; otherwise it is null, because nothing in the audit confirms the result.
/// </summary>
public sealed record TraceStep(
    int Pc,
    string Text,
    string Gloss,
    int[] Registers,
    int[]? RegistersAfter,
    int? WriteAddress,
    int? WriteBefore,
    int? WriteAfter);

/// <summary>
/// A replay of one activation of one neuron: RAM before, every recorded instruction with its registers, RAM after.
/// <para><see cref="Status"/>:</para>
/// <list type="bullet">
/// <item><c>verified</c>: ran to HALT, every step follows from the one before, and replaying the recorded writes over
/// RAM-before reproduces the machine's RAM-after exactly. Only this status sets <see cref="Verified"/>.</item>
/// <item><c>faulted</c>: the VM recorded a fault. Steps are the executed prefix; the recorded writes agree with RAM-after.</item>
/// <item><c>faulted-inconsistent</c>: a recorded fault whose prefix does not reproduce RAM-after.</item>
/// <item><c>inconsistent</c>: no fault was recorded, but the replay does not reproduce the machine.</item>
/// <item><c>interrupted</c>: the recording stops before the activation's end (for example a hard limit).</item>
/// </list>
/// </summary>
public sealed record ActivationTrace(
    string Kind,
    int Input,
    int[] RamBefore,
    int[] RamAfter,
    IReadOnlyList<TraceStep> Steps,
    bool Verified,
    string Status = "verified",
    string? Fault = null,
    int Neuron = 0,
    long Tick = 0);

/// <summary>How a particular program names its RAM cells, inputs and sends in step glosses.</summary>
public sealed record TraceGlossary(
    Func<int, string?> CellName,
    Func<int, string> DescribeInput,
    Func<int, string> DescribeSend)
{
    /// <summary>Plain addresses, plain numbers: the Circuit Designer default.</summary>
    public static TraceGlossary Plain(IReadOnlyDictionary<int, string>? cells = null) => new(
        a => cells is not null && cells.TryGetValue(a, out var n) ? n : null,
        v => $"incoming byte {v}",
        v => $"send {v} on every outgoing wire");
}

/// <summary>Thrown when bytecode contains an instruction the playground cannot decode or does not allow.</summary>
public sealed class UnsupportedInstructionException(int pc, string message) : FormatException(message)
{
    public int Pc { get; } = pc;
}

/// <summary>Decodes one compiled program. Independent of where the bytecode came from.</summary>
public sealed class ProgramDecoder
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private readonly Dictionary<int, Instr> byPc;

    internal sealed record Instr(int Pc, OpCode Op, byte[] Args)
    {
        public int Length => 1 + Args.Length;
        public int Target => Args[^2] | (Args[^1] << 8);
    }

    /// <summary>Operations both the replay decoder and the Circuit Designer support.</summary>
    public static readonly IReadOnlySet<OpCode> DesignerSubset = new HashSet<OpCode>
    {
        OpCode.ReadSpike, OpCode.LoadImmediate, OpCode.Move, OpCode.Add, OpCode.Subtract, OpCode.GreaterThan,
        OpCode.JumpIfZero, OpCode.Jump, OpCode.LoadMemory, OpCode.StoreMemory, OpCode.Transmit, OpCode.Nop, OpCode.Halt,
    };

    public ProgramDecoder(byte[] bytecode, IReadOnlySet<OpCode>? allowed = null)
    {
        Bytecode = bytecode.ToArray();
        var list = new List<Instr>();
        for (int pc = 0; pc < Bytecode.Length;)
        {
            var op = (OpCode)Bytecode[pc];
            int n = ArgCount(op) ?? throw new UnsupportedInstructionException(pc, $"Byte {pc}: opcode 0x{Bytecode[pc]:X2} cannot be decoded.");
            if (allowed is not null && !allowed.Contains(op))
                throw new UnsupportedInstructionException(pc, $"Byte {pc}: {op} is not supported here.");
            if (pc + 1 + n > Bytecode.Length) throw new UnsupportedInstructionException(pc, $"Byte {pc}: truncated instruction.");
            list.Add(new Instr(pc, op, Bytecode[(pc + 1)..(pc + 1 + n)]));
            pc += 1 + n;
        }
        byPc = list.ToDictionary(i => i.Pc);
        foreach (var i in list.Where(i => i.Op is OpCode.Jump or OpCode.JumpIfZero))
            if (!byPc.ContainsKey(i.Target))
                throw new UnsupportedInstructionException(i.Pc, $"Byte {i.Pc}: jump target {i.Target} is not an instruction boundary.");
        var targets = list.Where(i => i.Op is OpCode.Jump or OpCode.JumpIfZero).Select(i => i.Target).ToHashSet();
        Lines = list.Select(i => new ProgramLine(i.Pc, i.Length, Text(i), targets.Contains(i.Pc))).ToArray();
    }

    public byte[] Bytecode { get; }
    public IReadOnlyList<ProgramLine> Lines { get; }
    internal bool TryGet(int pc, out Instr instr) => byPc.TryGetValue(pc, out instr!);
    internal Instr At(int pc) => byPc[pc];
    public OpCode OpAt(int pc) => byPc[pc].Op;
    public int? JumpTargetAt(int pc) => byPc[pc].Op is OpCode.Jump or OpCode.JumpIfZero ? byPc[pc].Target : null;

    private static int? ArgCount(OpCode op) => op switch
    {
        OpCode.Nop or OpCode.Halt or OpCode.Yield => 0,
        OpCode.ReadSpike or OpCode.Transmit or OpCode.ReadEventKind => 1,
        OpCode.LoadImmediate or OpCode.Move or OpCode.Add or OpCode.Subtract or OpCode.LoadMemory
            or OpCode.StoreMemory or OpCode.Jump or OpCode.LoadIndirect or OpCode.StoreIndirect => 2,
        OpCode.GreaterThan or OpCode.JumpIfZero => 3,
        _ => null,
    };

    internal static string Text(Instr i)
    {
        var a = i.Args;
        string R(int k) => "R" + a[k].ToString(Inv);
        return i.Op switch
        {
            OpCode.Nop => "NOP",
            OpCode.Halt => "HALT",
            OpCode.Yield => "YIELD",
            OpCode.ReadSpike => $"READ {R(0)}",
            OpCode.ReadEventKind => $"KIND {R(0)}",
            OpCode.Transmit => $"SEND {R(0)}",
            OpCode.LoadImmediate => $"CONST {R(0)} {a[1]}",
            OpCode.Move => $"MOV {R(0)} {R(1)}",
            OpCode.Add => $"ADD {R(0)} {R(1)}",
            OpCode.Subtract => $"SUB {R(0)} {R(1)}",
            OpCode.LoadMemory => $"LDR {R(0)} {a[1]}",
            OpCode.StoreMemory => $"STR {a[0]} {R(1)}",
            OpCode.LoadIndirect => $"LDI {R(0)} {R(1)}",
            OpCode.StoreIndirect => $"STI {R(0)} {R(1)}",
            OpCode.GreaterThan => $"GT {R(0)} {R(1)} {R(2)}",
            OpCode.JumpIfZero => $"JZ {R(0)} @{i.Target}",
            OpCode.Jump => $"JMP @{i.Target}",
            _ => i.Op.ToString(),
        };
    }
}

/// <summary>Rebuilds activations from audit rows. Shared by Adam's inspector and the Circuit Designer.</summary>
public static class TraceBuilder
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>A byte as the program means it: values above 127 are also shown as negative.</summary>
    internal static string Val(int v) => v > 127 ? $"{v} (−{256 - v})" : v.ToString(Inv);

    private static string Cell(TraceGlossary g, int address) =>
        g.CellName(address) is { } name ? $"RAM[{address}] {name}" : $"RAM[{address}]";

    private static string Gloss(ProgramDecoder.Instr i, int[] reg, int[] ram, int input, TraceGlossary g, out (int Address, int Value)? write)
    {
        write = null;
        var a = i.Args;
        switch (i.Op)
        {
            case OpCode.ReadSpike: return $"R{a[0]} ← {g.DescribeInput(input)}";
            case OpCode.ReadEventKind: return $"R{a[0]} ← event kind";
            case OpCode.LoadImmediate: return $"R{a[0]} ← {a[1]}";
            case OpCode.Move: return $"R{a[0]} ← R{a[1]} = {Val(reg[a[1]])}";
            case OpCode.Add: return $"R{a[0]} ← {reg[a[0]]} + {reg[a[1]]} = {Val((reg[a[0]] + reg[a[1]]) & 255)}";
            case OpCode.Subtract: return $"R{a[0]} ← {reg[a[0]]} − {reg[a[1]]} = {Val((reg[a[0]] - reg[a[1]]) & 255)}";
            case OpCode.GreaterThan:
                return $"R{a[0]} ← is {reg[a[1]]} > {reg[a[2]]}? {(reg[a[1]] > reg[a[2]] ? "yes, 1" : "no, 0")}";
            case OpCode.JumpIfZero:
                return reg[a[0]] == 0 ? $"R{a[0]} is 0, so jump to @{i.Target}" : $"R{a[0]} is {reg[a[0]]}, not 0, so continue";
            case OpCode.Jump: return $"jump to @{i.Target}";
            case OpCode.LoadMemory: return $"R{a[0]} ← {Cell(g, a[1])} = {Val(ram[a[1]])}";
            case OpCode.LoadIndirect: return $"R{a[0]} ← {Cell(g, reg[a[1]])} = {Val(ram[reg[a[1]]])}";
            case OpCode.StoreMemory:
                write = (a[0], reg[a[1]]);
                return $"{Cell(g, a[0])} ← R{a[1]} = {Val(reg[a[1]])}";
            case OpCode.StoreIndirect:
                write = (reg[a[0]], reg[a[1]]);
                return $"{Cell(g, reg[a[0]])} ← R{a[1]} = {Val(reg[a[1]])}";
            case OpCode.Transmit: return $"R{a[0]} = {reg[a[0]]}: {g.DescribeSend(reg[a[0]])}";
            case OpCode.Halt: return "stop and wait for the next message";
            case OpCode.Yield: return "yield";
            case OpCode.Nop: return "nothing (a landing point for jumps)";
            default: return i.Op.ToString();
        }
    }

    /// <summary>Instructions that never change a register. For any other last step the result is not in the audit.</summary>
    private static bool KeepsRegisters(OpCode op) => op is OpCode.Nop or OpCode.Jump or OpCode.JumpIfZero or OpCode.Transmit
        or OpCode.StoreMemory or OpCode.StoreIndirect or OpCode.Yield or OpCode.Halt;

    private static int[] Hex(string hex) => Convert.FromHexString(hex).Select(b => (int)b).ToArray();

    /// <summary>
    /// Rebuilds one activation. <paramref name="rows"/> must start at the neuron's <c>local-before</c> row and run, in
    /// audit order, through its <c>local-after</c> row (or to the end of the recording if it was cut short).
    /// Rows of other actors in between are ignored. Never throws for a faulted or incomplete recording; the
    /// <see cref="ActivationTrace.Status"/> says what could be established.
    /// </summary>
    public static ActivationTrace Build(ProgramDecoder decoder, TraceGlossary glossary, string kind, int neuron,
        IReadOnlyList<MachineAuditEntry> rows)
    {
        var own = rows.Where(r => r.Origin == "VM" && r.Actor == neuron).ToArray();
        if (own.Length == 0 || own[0].Operation != "local-before")
            throw new ArgumentException("An activation starts at the neuron's local-before row.", nameof(rows));
        int end = Array.FindIndex(own, 1, r => r.Operation == "local-after");
        int next = Array.FindIndex(own, 1, r => r.Operation == "local-before");
        if (next >= 0 && (end < 0 || next < end)) end = -1;   // another activation began first: this one was cut short
        var activation = own.Take(end < 0 ? own.Length : end).FirstOrDefault(r => r.Operation == "activation");

        int input = ParseInput(own[0].Detail);
        int[] ramBefore = Hex(own[0].Before);
        int[] ramAfter = end >= 0 ? Hex(own[end].After) : ramBefore.ToArray();
        var executed = own.Skip(1).Take((end < 0 ? (next < 0 ? own.Length : next) : end) - 1)
            .Where(r => r.Operation == "instruction").ToArray();

        int[] ram = ramBefore.ToArray();
        var steps = new List<TraceStep>(executed.Length);
        bool flow = executed.Length > 0 && executed[0].InstructionOffset == 0;
        bool decodable = true;
        for (int k = 0; k < executed.Length; k++)
        {
            var row = executed[k];
            if (!decoder.TryGet(row.InstructionOffset, out var instr) || (int)instr.Op != int.Parse(row.Before, Inv))
            {
                decodable = false;   // the recording does not match this program: stop rather than guess
                break;
            }
            int[] reg = Hex(row.Detail);
            int[]? regAfter = k + 1 < executed.Length ? Hex(executed[k + 1].Detail) : KeepsRegisters(instr.Op) ? reg : null;
            string gloss = Gloss(instr, reg, ram, input, glossary, out var write);
            int? before = null;
            if (write is { } w) { before = ram[w.Address]; ram[w.Address] = w.Value; }
            if (k + 1 < executed.Length)
            {
                int nextPc = executed[k + 1].InstructionOffset;
                int fallthrough = instr.Pc + instr.Length;
                flow &= instr.Op switch
                {
                    OpCode.Jump => nextPc == instr.Target,
                    OpCode.JumpIfZero => nextPc == (reg[instr.Args[0]] == 0 ? instr.Target : fallthrough),
                    OpCode.Halt or OpCode.Yield => false,
                    _ => nextPc == fallthrough,
                };
            }
            steps.Add(new TraceStep(instr.Pc, ProgramDecoder.Text(instr), gloss, reg, regAfter, write?.Address, before, write?.Value));
        }

        bool ramMatches = end >= 0 && decodable && ram.SequenceEqual(ramAfter);
        string? fault = activation is { Success: false } ? FaultOf(activation.Detail) : null;
        string status;
        if (end < 0) status = "interrupted";
        else if (fault is not null) status = flow && ramMatches ? "faulted" : "faulted-inconsistent";
        else
        {
            bool halted = steps.Count > 0 && steps[^1].Text is "HALT" or "YIELD";
            status = flow && halted && ramMatches ? "verified" : "inconsistent";
        }
        return new ActivationTrace(kind, input, ramBefore, ramAfter, steps, status == "verified", status, fault, neuron, own[0].Tick);
    }

    private static int ParseInput(string detail)
    {
        foreach (var part in detail.Split(';'))
            if (part.StartsWith("input=", StringComparison.Ordinal) && int.TryParse(part.AsSpan(6), NumberStyles.Integer, Inv, out var v))
                return v;
        return -1;
    }

    private static string FaultOf(string detail)
    {
        int i = detail.IndexOf("fault=", StringComparison.Ordinal);
        var text = i < 0 ? "" : detail[(i + 6)..];
        return text.Length == 0 ? "The VM reported a fault." : text;
    }
}

/// <summary>Adam's program, cell names and wording, on top of the shared decoder.</summary>
public static class NeuronTrace
{
    private static readonly ProgramDecoder Decoder = new(FeatureProgram.Get("adaptive", 4));

    /// <summary>The owner neuron's id inside <see cref="FeatureLearner"/>.</summary>
    public const int OwnerNeuron = 0;

    /// <summary>What each RAM cell Adam's program uses means.</summary>
    public static readonly IReadOnlyDictionary<int, string> RamNames = new Dictionary<int, string>
    {
        [0] = "preference", [1] = "color votes", [2] = "shape votes",
        [7] = "color forecast", [8] = "shape forecast", [9] = "last card",
        [10] = "waiting flag", [11] = "color bit", [12] = "shape bit",
    };

    private static readonly TraceGlossary Adam = new(
        a => RamNames.TryGetValue(a, out var n) ? n : null,
        v => $"incoming spike {v} ({(v is >= 0 and < 4 ? "card " + Cards.Names[v].ToLowerInvariant() : "lesson: " + Cards.Action(v - 4))})",
        v => $"send to the output neuron: {(v == 0 ? "Stand" : v == 1 ? "Sit" : "?")}");

    public static IReadOnlyList<ProgramLine> Program => Decoder.Lines;

    /// <summary>
    /// Rebuilds the owner neuron's single activation from audit rows the machine wrote while delivering one spike.
    /// Adam's inspector shows only verified recordings: anything else throws.
    /// </summary>
    public static ActivationTrace Build(string kind, int input, IEnumerable<MachineAuditEntry> rows)
    {
        var all = rows.ToArray();
        int begin = Array.FindIndex(all, r => r.Origin == "VM" && r.Actor == OwnerNeuron && r.Operation == "local-before");
        if (begin < 0 || all.Count(r => r.Origin == "VM" && r.Actor == OwnerNeuron && r.Operation == "local-before") != 1)
            throw new InvalidOperationException("Expected exactly one recorded activation of Adam's neuron.");
        var trace = TraceBuilder.Build(Decoder, Adam, kind, OwnerNeuron, all[begin..]);
        if (!trace.Verified || trace.Input != input)
            throw new InvalidOperationException("The instruction replay does not reproduce the machine's RAM.");
        return trace;
    }
}
