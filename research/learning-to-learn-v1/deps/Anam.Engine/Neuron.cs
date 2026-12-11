namespace Anam.Engine;

/// <summary>A single virtual microcontroller with private program memory and RAM.</summary>
internal sealed class Neuron
{
    public byte[]? Candidate { get; set; }
    public byte[]? SavedProgram { get; set; }
    public int Id { get; }
    public void ReplaceProgram(byte[] program) => Program = (byte[])program.Clone();
    public byte[] Program { get; private set; } = [];
    public byte[] Memory { get; }
    public bool Pinned { get; private set; }
    public long LastActivityTick { get; private set; }

    public Neuron(int id, int memoryBytes)
    {
        Id = id;
        Memory = new byte[memoryBytes];
    }

    public void Install(ReadOnlySpan<byte> program, bool pinned, long tick)
    {
        Program = program.ToArray();
        Candidate = null;
        SavedProgram = null;
        Pinned = pinned;
        LastActivityTick = tick;
        Array.Clear(Memory);
    }

    /// <summary>Changes a byte in the installed program only when it is a CONST immediate.</summary>
    public bool RewriteImmediate(int address, byte value)
    {
        // This is checked again on every write, even though the static verifier validates POKE targets.
        // Only the value operand of CONST can change; neither control flow nor operand placement can change.
        if (address < 2 || address >= Program.Length)
        {
            throw new InvalidOperationException("Attempted program write outside valid immediate operands.");
        }

        for (var pc = 0; pc < Program.Length;)
        {
            var opcode = (OpCode)Program[pc];
            var width = opcode switch
            {
                OpCode.CircuitAbort or OpCode.BeginEdit or OpCode.AbortEdit or OpCode.SaveCode or OpCode.Nop or OpCode.Halt or OpCode.Yield => 1,
                OpCode.CircuitCommit or OpCode.Commit or OpCode.Stage or OpCode.Recruit or OpCode.RestoreCode or OpCode.ReadSource or OpCode.ReadSpike or OpCode.Transmit or OpCode.ReadEventKind => 2,
                OpCode.LoadIndirect or OpCode.StoreIndirect or OpCode.CircuitTrial or OpCode.ReadCorrelation or OpCode.Link or OpCode.LoadImmediate or OpCode.Move or OpCode.Add or OpCode.Subtract or
                OpCode.LoadMemory or OpCode.StoreMemory or OpCode.Jump => 3,
                OpCode.CircuitBegin or OpCode.Patch or OpCode.Trial or OpCode.GreaterThan or OpCode.JumpIfZero or
                OpCode.ReadProgramByte or OpCode.WriteImmediate => 4,
                _ => throw new InvalidOperationException("Corrupted virtual bytecode.")
            };
            if (opcode == OpCode.LoadImmediate && pc + 2 == address)
            {
                if (Program[address] == value) return false;
                Program[address] = value;
                return true;
            }
            pc += width;
        }

        throw new InvalidOperationException("Only CONST immediate bytes are writable.");
    }

    internal Neuron DeepClone()
    {
        var copy = new Neuron(Id, Memory.Length);
        copy.Program = (byte[])Program.Clone();
        Memory.CopyTo(copy.Memory, 0);
        copy.Candidate = Candidate?.ToArray(); copy.SavedProgram = SavedProgram?.ToArray();
        copy.Pinned = Pinned; copy.LastActivityTick = LastActivityTick;
        return copy;
    }

    public void MarkActive(long tick) => LastActivityTick = tick;

    public void Forget()
    {
        Program = [];
        Candidate = null;
        SavedProgram = null;
        Array.Clear(Memory);
        Pinned = false;
    }
}
