using System.Globalization;

namespace Anam.Engine;

/// <summary>Two-pass assembler for Anam's bounded virtual instruction set.</summary>
public sealed class BytecodeAssembler
{
    /// <summary>Compiles a symbolic program into the virtual machine's executable bytecode.</summary>
    public byte[] Assemble(string source, int maximumBytes = 512)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (maximumBytes < 1 || maximumBytes > ushort.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumBytes));
        }

        var labels = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var instructions = new List<Statement>();
        var offset = 0;
        var lines = source.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var originalLine = lines[i];
            var commentIndex = originalLine.IndexOf(';');
            var line = (commentIndex >= 0 ? originalLine[..commentIndex] : originalLine).Trim();
            if (line.Length == 0) continue;
            var colon = line.IndexOf(':');
            if (colon >= 0)
            {
                var label = line[..colon].Trim();
                if (label.Length == 0 || !label.All(c => char.IsLetterOrDigit(c) || c == '_') ||
                    !labels.TryAdd(label, offset))
                {
                    throw new FormatException($"Line {i + 1}: invalid or duplicate label '{label}'.");
                }

                line = line[(colon + 1)..].Trim();
                if (line.Length == 0) continue;
            }

            var parts = line.Replace(',', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var operation = parts[0].ToUpperInvariant();
            var length = InstructionLength(operation);
            if (parts.Length - 1 != OperandCount(operation))
            {
                throw new FormatException($"Line {i + 1}: {operation} expects {OperandCount(operation)} operands.");
            }

            instructions.Add(new Statement(i + 1, offset, operation, parts[1..]));
            offset = checked(offset + length);
            if (offset > maximumBytes)
            {
                throw new FormatException($"Program exceeds {maximumBytes} bytes.");
            }
        }

        if (offset == 0) throw new FormatException("A neuron program cannot be empty.");
        var output = new List<byte>(offset);
        foreach (var statement in instructions)
        {
            try
            {
                var args = statement.Operands;
                switch (statement.Operation)
                {
                    case "CBEGIN": output.Add((byte)OpCode.CircuitBegin); foreach (var arg in args) output.Add(Register(arg)); break;
                    case "CTRIAL": Binary(OpCode.CircuitTrial); break;
                    case "CCOMMIT": output.Add((byte)OpCode.CircuitCommit); output.Add(Register(args[0])); break;
                    case "CABORT": output.Add((byte)OpCode.CircuitAbort); break;
                    case "LDI": Binary(OpCode.LoadIndirect); break;
                    case "STI": Binary(OpCode.StoreIndirect); break;
                    case "SOURCE": output.Add((byte)OpCode.ReadSource); output.Add(Register(args[0])); break;
                    case "CORRELATION": Binary(OpCode.ReadCorrelation); break;
                    case "BEGIN": output.Add((byte)OpCode.BeginEdit); break;
                    case "ABORT": output.Add((byte)OpCode.AbortEdit); break;
                    case "SAVE": output.Add((byte)OpCode.SaveCode); break;
                    case "PATCH":
                        output.Add((byte)OpCode.Patch);
                        var patchAddress = labels.TryGetValue(args[0], out var pos) ? pos : int.Parse(args[0], CultureInfo.InvariantCulture);
                        if (patchAddress < 0 || patchAddress > ushort.MaxValue) throw new FormatException("Invalid PATCH address.");
                        output.Add((byte)patchAddress); output.Add((byte)(patchAddress >> 8)); output.Add(Register(args[1])); break;
                    case "COMMIT": output.Add((byte)OpCode.Commit); output.Add(Register(args[0])); break;
                    case "STAGE": output.Add((byte)OpCode.Stage); output.Add(Register(args[0])); break;
                    case "RECRUIT": output.Add((byte)OpCode.Recruit); output.Add(Register(args[0])); break;
                    case "RESTORE": output.Add((byte)OpCode.RestoreCode); output.Add(Register(args[0])); break;
                    case "LINK": Binary(OpCode.Link); break;
                    case "TRIAL": output.Add((byte)OpCode.Trial); foreach (var arg in args) output.Add(Register(arg)); break;
                    case "NOP": output.Add((byte)OpCode.Nop); break;
                    case "READ": output.Add((byte)OpCode.ReadSpike); output.Add(Register(args[0])); break;
                    case "KIND": output.Add((byte)OpCode.ReadEventKind); output.Add(Register(args[0])); break;
                    case "PEEK":
                        output.Add((byte)OpCode.ReadProgramByte);
                        output.Add(Register(args[0])); Address(args[1]);
                        break;
                    case "POKE":
                        output.Add((byte)OpCode.WriteImmediate);
                        Address(args[0]); output.Add(Register(args[1]));
                        break;
                    case "CONST": output.Add((byte)OpCode.LoadImmediate); output.Add(Register(args[0])); output.Add(Byte(args[1])); break;
                    case "MOV": Binary(OpCode.Move); break;
                    case "ADD": Binary(OpCode.Add); break;
                    case "SUB": Binary(OpCode.Subtract); break;
                    case "GT":
                        output.Add((byte)OpCode.GreaterThan);
                        output.Add(Register(args[0])); output.Add(Register(args[1])); output.Add(Register(args[2]));
                        break;
                    case "JZ":
                        output.Add((byte)OpCode.JumpIfZero);
                        output.Add(Register(args[0])); Jump(args[1]);
                        break;
                    case "JMP": output.Add((byte)OpCode.Jump); Jump(args[0]); break;
                    case "SEND": output.Add((byte)OpCode.Transmit); output.Add(Register(args[0])); break;
                    case "LDR": output.Add((byte)OpCode.LoadMemory); output.Add(Register(args[0])); output.Add(Byte(args[1])); break;
                    case "STR": output.Add((byte)OpCode.StoreMemory); output.Add(Byte(args[0])); output.Add(Register(args[1])); break;
                    case "YIELD": output.Add((byte)OpCode.Yield); break;
                    case "HALT": output.Add((byte)OpCode.Halt); break;
                }

                void Binary(OpCode code)
                {
                    output.Add((byte)code);
                    output.Add(Register(args[0])); output.Add(Register(args[1]));
                }

                void Address(string token)
                {
                    // Symbolic addresses select the value operand of a labeled CONST instruction.
                    var address = labels.TryGetValue(token, out var position)
                        ? checked(position + 2)
                        : int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out var absolute)
                            ? absolute : throw new FormatException($"Unknown program address '{token}'.");
                    if (address < 0 || address >= offset) throw new FormatException($"Program address '{token}' is out of range.");
                    output.Add((byte)address);
                    output.Add((byte)(address >> 8));
                }

                void Jump(string token)
                {
                    if (!labels.TryGetValue(token, out var destination))
                    {
                        throw new FormatException($"Unknown jump label '{token}'.");
                    }

                    output.Add((byte)(destination & 0xff));
                    output.Add((byte)(destination >> 8));
                }
            }
            catch (FormatException ex)
            {
                throw new FormatException($"Line {statement.Line}: {ex.Message}", ex);
            }
        }

        return output.ToArray();
    }

    private static int InstructionLength(string operation) => operation switch
    {
        "CABORT" or "BEGIN" or "ABORT" or "SAVE" or "NOP" or "YIELD" or "HALT" => 1,
        "CCOMMIT" or "SOURCE" or "COMMIT" or "STAGE" or "RECRUIT" or "RESTORE" or "READ" or "SEND" or "KIND" => 2,
        "LDI" or "STI" or "CTRIAL" or "CORRELATION" or "LINK" or "CONST" or "MOV" or "ADD" or "SUB" or "LDR" or "STR" or "JMP" => 3,
        "CBEGIN" or "TRIAL" or "PATCH" or "GT" or "JZ" or "PEEK" or "POKE" => 4,
        _ => throw new FormatException($"Unknown instruction '{operation}'.")
    };

    private static int OperandCount(string operation) => operation switch
    {
        "CABORT" or "BEGIN" or "ABORT" or "SAVE" or "NOP" or "YIELD" or "HALT" => 0,
        "CCOMMIT" or "SOURCE" or "COMMIT" or "STAGE" or "RECRUIT" or "RESTORE" or "READ" or "SEND" or "JMP" or "KIND" => 1,
        "LDI" or "STI" or "CTRIAL" or "CORRELATION" or "LINK" or "PATCH" or "CONST" or "MOV" or "ADD" or "SUB" or "LDR" or "STR" or "JZ" or "PEEK" or "POKE" => 2,
        "CBEGIN" or "TRIAL" or "GT" => 3,
        _ => throw new FormatException($"Unknown instruction '{operation}'.")
    };

    private static byte Register(string token)
    {
        if (token.Length < 2 || char.ToUpperInvariant(token[0]) != 'R' ||
            !byte.TryParse(token.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var register) || register >= 8)
        {
            throw new FormatException($"Invalid register '{token}', expected R0 to R7.");
        }

        return register;
    }

    private static byte Byte(string token)
    {
        if (!byte.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            throw new FormatException($"Invalid byte literal '{token}'.");
        }

        return value;
    }

    private sealed record Statement(int Line, int Offset, string Operation, string[] Operands);
}
