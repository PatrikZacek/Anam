namespace Anam.Engine;

/// <summary>Rejects invalid or partially encoded bytecode before it reaches the VM.</summary>
public sealed class BytecodeVerifier
{
    /// <summary>Checks the instruction stream, its operands and all jump destinations.</summary>
    public void Verify(ReadOnlySpan<byte> program)
    {
        if (program.IsEmpty) throw new FormatException("Program is empty.");
        var starts = new HashSet<int>();
        var jumps = new List<int>();
        var writes = new List<int>();
        var reads = new List<int>();
        var immediates = new HashSet<int>();
        for (var pc = 0; pc < program.Length;)
        {
            starts.Add(pc);
            var operation = (OpCode)program[pc];
            var width = Width(operation);
            if (pc + width > program.Length) throw new FormatException($"Truncated instruction at {pc}.");
            if (operation == OpCode.LoadImmediate) immediates.Add(pc + 2);
            switch (operation)
            {
                case OpCode.CircuitCommit:
                case OpCode.Commit:
                case OpCode.Stage:
                case OpCode.Recruit:
                case OpCode.RestoreCode:
                case OpCode.ReadSource:
                case OpCode.ReadEventKind:
                    CheckRegister(program[pc + 1], pc);
                    break;
                case OpCode.ReadProgramByte:
                    CheckRegister(program[pc + 1], pc);
                    reads.Add(program[pc + 2] | (program[pc + 3] << 8));
                    break;
                case OpCode.Patch:
                    CheckRegister(program[pc + 3], pc);
                    break;
                case OpCode.WriteImmediate:
                    CheckRegister(program[pc + 3], pc);
                    writes.Add(program[pc + 1] | (program[pc + 2] << 8));
                    break;
                case OpCode.ReadSpike:
                case OpCode.Transmit:
                case OpCode.LoadImmediate:
                case OpCode.LoadMemory:
                    CheckRegister(program[pc + 1], pc);
                    break;
                case OpCode.LoadIndirect:
                case OpCode.StoreIndirect:
                case OpCode.CircuitTrial:
                case OpCode.ReadCorrelation:
                case OpCode.Link:
                case OpCode.Move:
                case OpCode.Add:
                case OpCode.Subtract:
                    CheckRegister(program[pc + 1], pc);
                    CheckRegister(program[pc + 2], pc);
                    break;
                case OpCode.CircuitBegin:
                case OpCode.Trial:
                case OpCode.GreaterThan:
                    for (var index = 1; index <= 3; index++) CheckRegister(program[pc + index], pc);
                    break;
                case OpCode.JumpIfZero:
                    CheckRegister(program[pc + 1], pc);
                    jumps.Add(program[pc + 2] | (program[pc + 3] << 8));
                    break;
                case OpCode.Jump:
                    jumps.Add(program[pc + 1] | (program[pc + 2] << 8));
                    break;
                case OpCode.StoreMemory:
                    CheckRegister(program[pc + 2], pc);
                    break;
            }

            pc += width;
        }

        foreach (var address in reads)
        {
            if (address >= program.Length) throw new FormatException($"Program read from out-of-range address {address}.");
        }
        foreach (var address in writes)
        {
            if (!immediates.Contains(address))
                throw new FormatException($"Program write must target a CONST immediate operand, got {address}.");
        }

        foreach (var target in jumps)
        {
            if (!starts.Contains(target)) throw new FormatException($"Jump into non-instruction offset {target}.");
        }
    }

    internal static int Width(OpCode operation) => operation switch
            {
                OpCode.CircuitAbort or OpCode.BeginEdit or OpCode.AbortEdit or OpCode.SaveCode or OpCode.Nop or OpCode.Yield or OpCode.Halt => 1,
                OpCode.CircuitCommit or OpCode.Commit or OpCode.Stage or OpCode.Recruit or OpCode.RestoreCode or OpCode.ReadSource or OpCode.ReadSpike or OpCode.Transmit or OpCode.ReadEventKind => 2,
                OpCode.LoadIndirect or OpCode.StoreIndirect or OpCode.CircuitTrial or OpCode.ReadCorrelation or OpCode.Link or OpCode.LoadImmediate or OpCode.Move or OpCode.Add or OpCode.Subtract or
                OpCode.LoadMemory or OpCode.StoreMemory or OpCode.Jump => 3,
                OpCode.CircuitBegin or OpCode.Patch or OpCode.Trial or OpCode.GreaterThan or OpCode.JumpIfZero or OpCode.ReadProgramByte or OpCode.WriteImmediate => 4,
                _ => throw new FormatException("Unknown opcode.")
            };

    private static void CheckRegister(byte value, int pc)
    {
        if (value >= 8) throw new FormatException($"Invalid register {value} at instruction {pc}.");
    }
}
