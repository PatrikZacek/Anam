using System.Globalization;
using Anam.Engine;
using Anam.L2L;

namespace Anam.Playground;

/// <summary>One line of the neuron's program, decoded from the frozen bytecode.</summary>
public sealed record ProgramLine(int Pc, int Length, string Text, bool IsTarget);

/// <summary>
/// One executed instruction, as the machine's audit recorded it: the program counter and the register image
/// before the instruction ran. Write fields are set only for instructions that store into RAM.
/// </summary>
public sealed record TraceStep(
    int Pc,
    string Text,
    string Gloss,
    int[] Registers,
    int[] RegistersAfter,
    int? WriteAddress,
    int? WriteBefore,
    int? WriteAfter);

/// <summary>
/// A full replay of one activation of Adam's neuron: RAM before, every instruction with its registers, RAM after.
/// <see cref="Verified"/> is true only if replaying the recorded writes over RAM-before reproduces the machine's
/// RAM-after exactly, and every recorded step follows from the one before it (straight-line, jump or branch).
/// </summary>
public sealed record ActivationTrace(
    string Kind,
    int Input,
    int[] RamBefore,
    int[] RamAfter,
    IReadOnlyList<TraceStep> Steps,
    bool Verified);

/// <summary>Decodes the frozen program and rebuilds activations from the machine's own audit rows.</summary>
public static class NeuronTrace
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly byte[] Bytecode = FeatureProgram.Get("adaptive", 4);
    private static readonly Dictionary<int, Instr> ByPc = Decode(Bytecode).ToDictionary(i => i.Pc);

    /// <summary>The owner neuron's id inside <see cref="FeatureLearner"/>.</summary>
    public const int OwnerNeuron = 0;

    /// <summary>What each RAM cell the program uses means.</summary>
    public static readonly IReadOnlyDictionary<int, string> RamNames = new Dictionary<int, string>
    {
        [0] = "preference", [1] = "color votes", [2] = "shape votes",
        [7] = "color forecast", [8] = "shape forecast", [9] = "last card",
        [10] = "waiting flag", [11] = "color bit", [12] = "shape bit",
    };

    public static IReadOnlyList<ProgramLine> Program { get; } = BuildListing();

    private sealed record Instr(int Pc, OpCode Op, byte[] Args)
    {
        public int Length => 1 + Args.Length;
        public int Target => Args[^2] | (Args[^1] << 8);
    }

    private static int ArgCount(OpCode op) => op switch
    {
        OpCode.Nop or OpCode.Halt or OpCode.Yield => 0,
        OpCode.ReadSpike or OpCode.Transmit or OpCode.ReadEventKind => 1,
        OpCode.LoadImmediate or OpCode.Move or OpCode.Add or OpCode.Subtract or OpCode.LoadMemory
            or OpCode.StoreMemory or OpCode.Jump or OpCode.LoadIndirect or OpCode.StoreIndirect => 2,
        OpCode.GreaterThan or OpCode.JumpIfZero => 3,
        _ => throw new InvalidOperationException($"The playground cannot decode opcode {op}."),
    };

    private static IEnumerable<Instr> Decode(byte[] code)
    {
        for (int pc = 0; pc < code.Length;)
        {
            var op = (OpCode)code[pc];
            int n = ArgCount(op);
            yield return new Instr(pc, op, code[(pc + 1)..(pc + 1 + n)]);
            pc += 1 + n;
        }
    }

    private static IReadOnlyList<ProgramLine> BuildListing()
    {
        var targets = ByPc.Values.Where(i => i.Op is OpCode.Jump or OpCode.JumpIfZero).Select(i => i.Target).ToHashSet();
        return ByPc.Values.OrderBy(i => i.Pc).Select(i => new ProgramLine(i.Pc, i.Length, Text(i), targets.Contains(i.Pc))).ToArray();
    }

    private static string Text(Instr i)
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

    /// <summary>A byte as the program means it: values above 127 are negative in the signed cells.</summary>
    private static string Val(int v) => v > 127 ? $"{v} (−{256 - v})" : v.ToString(Inv);

    private static string Cell(int address) =>
        RamNames.TryGetValue(address, out var name) ? $"RAM[{address}] {name}" : $"RAM[{address}]";

    private static string Gloss(Instr i, int[] reg, int[] ram, int input, out (int Address, int Value)? write)
    {
        write = null;
        var a = i.Args;
        switch (i.Op)
        {
            case OpCode.ReadSpike:
                return $"R{a[0]} ← incoming spike {input} ({(input < 4 ? "card " + Cards.Names[input].ToLowerInvariant() : "lesson: " + Cards.Action(input - 4))})";
            case OpCode.ReadEventKind: return $"R{a[0]} ← event kind";
            case OpCode.LoadImmediate: return $"R{a[0]} ← {a[1]}";
            case OpCode.Move: return $"R{a[0]} ← R{a[1]} = {Val(reg[a[1]])}";
            case OpCode.Add:
                return $"R{a[0]} ← {reg[a[0]]} + {reg[a[1]]} = {Val((reg[a[0]] + reg[a[1]]) & 255)}";
            case OpCode.Subtract:
                return $"R{a[0]} ← {reg[a[0]]} − {reg[a[1]]} = {Val((reg[a[0]] - reg[a[1]]) & 255)}";
            case OpCode.GreaterThan:
                return $"R{a[0]} ← is {reg[a[1]]} > {reg[a[2]]}? {(reg[a[1]] > reg[a[2]] ? "yes, 1" : "no, 0")}";
            case OpCode.JumpIfZero:
                return reg[a[0]] == 0 ? $"R{a[0]} is 0, so jump to @{i.Target}" : $"R{a[0]} is {reg[a[0]]}, not 0, so continue";
            case OpCode.Jump: return $"jump to @{i.Target}";
            case OpCode.LoadMemory: return $"R{a[0]} ← {Cell(a[1])} = {Val(ram[a[1]])}";
            case OpCode.LoadIndirect: return $"R{a[0]} ← {Cell(reg[a[1]])} = {Val(ram[reg[a[1]]])}";
            case OpCode.StoreMemory:
                write = (a[0], reg[a[1]]);
                return $"{Cell(a[0])} ← R{a[1]} = {Val(reg[a[1]])}";
            case OpCode.StoreIndirect:
                write = (reg[a[0]], reg[a[1]]);
                return $"{Cell(reg[a[0]])} ← R{a[1]} = {Val(reg[a[1]])}";
            case OpCode.Transmit:
                return $"send R{a[0]} = {reg[a[0]]} to the output neuron: {(reg[a[0]] == 0 ? "Stand" : reg[a[0]] == 1 ? "Sit" : "?")}";
            case OpCode.Halt: return "stop and wait for the next spike";
            case OpCode.Yield: return "yield";
            case OpCode.Nop: return "nothing (a landing point for jumps)";
            default: return i.Op.ToString();
        }
    }

    private static int[] Hex(string hex) => Convert.FromHexString(hex).Select(b => (int)b).ToArray();

    /// <summary>
    /// Rebuilds the owner neuron's single activation from audit rows the machine wrote while delivering one spike.
    /// Throws if the rows are not one complete activation, or if the replay does not reproduce the machine.
    /// </summary>
    public static ActivationTrace Build(string kind, int input, IEnumerable<MachineAuditEntry> rows)
    {
        var own = rows.Where(r => r.Origin == "VM" && r.Actor == OwnerNeuron).ToArray();
        int begin = Array.FindIndex(own, r => r.Operation == "local-before");
        int end = Array.FindIndex(own, r => r.Operation == "local-after");
        if (begin < 0 || end < begin || own.Count(r => r.Operation == "local-before") != 1)
            throw new InvalidOperationException("Expected exactly one recorded activation of Adam's neuron.");

        int[] ramBefore = Hex(own[begin].Before);
        int[] ramAfter = Hex(own[end].After);
        var executed = own[(begin + 1)..end].Where(r => r.Operation == "instruction").ToArray();

        int[] ram = (int[])ramBefore.Clone();
        var steps = new List<TraceStep>(executed.Length);
        bool flow = executed.Length > 0 && executed[0].InstructionOffset == 0;
        for (int k = 0; k < executed.Length; k++)
        {
            var row = executed[k];
            if (!ByPc.TryGetValue(row.InstructionOffset, out var instr) || (int)instr.Op != int.Parse(row.Before, Inv))
                throw new InvalidOperationException($"Recorded instruction at {row.InstructionOffset} does not match the program.");
            int[] reg = Hex(row.Detail);
            int[] regAfter = k + 1 < executed.Length ? Hex(executed[k + 1].Detail) : reg;
            string gloss = Gloss(instr, reg, ram, input, out var write);
            int? before = null;
            if (write is { } w) { before = ram[w.Address]; ram[w.Address] = w.Value; }

            if (k + 1 < executed.Length)
            {
                int next = executed[k + 1].InstructionOffset;
                int fallthrough = instr.Pc + instr.Length;
                flow &= instr.Op switch
                {
                    OpCode.Jump => next == instr.Target,
                    OpCode.JumpIfZero => next == (reg[instr.Args[0]] == 0 ? instr.Target : fallthrough),
                    OpCode.Halt or OpCode.Yield => false,
                    _ => next == fallthrough,
                };
            }
            else flow &= instr.Op is OpCode.Halt or OpCode.Yield;

            steps.Add(new TraceStep(instr.Pc, Text(instr), gloss, reg, regAfter, write?.Address, before, write?.Value));
        }

        bool verified = flow && ram.SequenceEqual(ramAfter);
        if (!verified)
            throw new InvalidOperationException("The instruction replay does not reproduce the machine's RAM.");
        return new ActivationTrace(kind, input, ramBefore, ramAfter, steps, verified);
    }
}
