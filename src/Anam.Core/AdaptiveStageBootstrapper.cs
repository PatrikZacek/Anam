using Anam.Engine;

namespace Anam.Core;

/// <summary>Bootstraps an explicitly provided local learning microprogram around a Core-produced stage.</summary>
public sealed class AdaptiveStageBootstrapper
{
    /// <summary>
    /// Instruments a validated canonical subtract stage with local 1-bit-feedback search.
    /// This is deliberately preauthored learning microcode, NOT emergent learning or an LLM-generated learning policy.
    /// </summary>
    public AdaptiveStageProgram Build(ReadOnlySpan<byte> originalStage, int maximumBytes = 512)
    {
        if (originalStage.Length != 11 ||
            originalStage[0] != (byte)OpCode.ReadSpike ||
            originalStage[2] != (byte)OpCode.LoadImmediate ||
            originalStage[4] != 4 ||
            originalStage[5] != (byte)OpCode.Subtract ||
            originalStage[8] != (byte)OpCode.Transmit ||
            originalStage[10] != (byte)OpCode.Halt ||
            originalStage[1] != originalStage[6] ||
            originalStage[1] != originalStage[9] ||
            originalStage[3] != originalStage[7] ||
            originalStage[1] == originalStage[3])
        {
            throw new FormatException(
                "Experiment 003A requires a canonical Core-produced Stage B: READ Rn, CONST Rm 4, SUB Rn Rm, SEND Rn, HALT. " +
                "The stage is not rewritten silently; try another valid 002 seed.");
        }

        var inputReg = originalStage[1];
        var coefficientReg = originalStage[3];
        var scratch = Enumerable.Range(0, 8)
            .Where(x => x != inputReg && x != coefficientReg)
            .Take(4).ToArray();
        var kind = scratch[0];
        var feedback = scratch[1];
        var candidate = scratch[2];
        var one = scratch[3];

        var assembly = $"""
            KIND R{kind}
            JZ R{kind} compute
            READ R{feedback}
            JZ R{feedback} failed
            HALT
            failed:
            PEEK R{candidate} coefficient
            CONST R{one} 1
            ADD R{candidate} R{one}
            POKE coefficient R{candidate}
            HALT
            compute:
            READ R{inputReg}
            coefficient: CONST R{coefficientReg} 4
            SUB R{inputReg} R{coefficientReg}
            SEND R{inputReg}
            HALT
            """;
        var bytecode = new BytecodeAssembler().Assemble(assembly, maximumBytes);
        new BytecodeVerifier().Verify(bytecode);
        var position = -1;
        for (var index = 0; index <= bytecode.Length - 3; index++)
        {
            if (bytecode[index] == (byte)OpCode.LoadImmediate &&
                bytecode[index + 1] == coefficientReg && bytecode[index + 2] == 4)
            {
                position = index + 2;
                break;
            }
        }
        if (position < 0) throw new InvalidOperationException("Could not find the adaptively writable immediate.");
        return new AdaptiveStageProgram(bytecode, position, assembly);
    }
}
