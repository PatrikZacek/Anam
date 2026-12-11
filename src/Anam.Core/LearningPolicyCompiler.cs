using System.Text.RegularExpressions;
using Anam.Engine;

namespace Anam.Core;

/// <summary>Compiles a self-modifying learner while restricting writes to one CONST operand.</summary>
public sealed class LearningPolicyCompiler
{
    /// <summary>Accepts a bounded feedback-driven stage with only one mutable arithmetic parameter.</summary>
    public CompiledLearningPolicy Compile(string assembly, int maximumBytes = 512)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assembly);
        // The public named coefficient is an interface contract, not a hint about hidden targets.
        if (!Regex.IsMatch(assembly,
                @"(?im)^\s*coefficient\s*:\s*(?:\r?\n\s*)?CONST\s+R[0-7]\s+4\s*(?:;[^\r\n]*)?$"))
        {
            throw new FormatException("Learner must declare 'coefficient: CONST Rn 4'.");
        }

        var code = new BytecodeAssembler().Assemble(assembly, maximumBytes);
        new BytecodeVerifier().Verify(code);
        var writeAddresses = new List<int>();
        var hasFeedbackKind = false;
        var hasReadProgramByte = false;
        var hasSubtract = false;
        var hasSend = false;
        for (var pc = 0; pc < code.Length;)
        {
            var op = (OpCode)code[pc];
            hasFeedbackKind |= op == OpCode.ReadEventKind;
            hasReadProgramByte |= op == OpCode.ReadProgramByte;
            hasSubtract |= op == OpCode.Subtract;
            hasSend |= op == OpCode.Transmit;
            if (op == OpCode.WriteImmediate)
                writeAddresses.Add(code[pc + 1] | (code[pc + 2] << 8));
            pc += InstructionLength(op);
        }

        if (!hasFeedbackKind || !hasReadProgramByte || !hasSubtract || !hasSend ||
            writeAddresses.Count == 0 || writeAddresses.Distinct().Count() != 1)
        {
            throw new FormatException("Learner must read event kind, inspect its code, subtract, transmit and POKE one coefficient only.");
        }

        var immediate = writeAddresses[0];
        if (immediate < 2 || code[immediate - 2] != (byte)OpCode.LoadImmediate || code[immediate] != 4)
            throw new FormatException("POKE must target the initial CONST coefficient immediate (value 4).");

        return new CompiledLearningPolicy(code, immediate, assembly);
    }

    private static int InstructionLength(OpCode operation) => operation switch
    {
        OpCode.Nop or OpCode.Halt or OpCode.Yield => 1,
        OpCode.ReadSpike or OpCode.Transmit or OpCode.ReadEventKind => 2,
        OpCode.LoadImmediate or OpCode.Move or OpCode.Add or OpCode.Subtract or
        OpCode.LoadMemory or OpCode.StoreMemory or OpCode.Jump => 3,
        OpCode.GreaterThan or OpCode.JumpIfZero or OpCode.ReadProgramByte or OpCode.WriteImmediate => 4,
        _ => throw new FormatException($"Unknown virtual opcode {operation}.")
    };
}
