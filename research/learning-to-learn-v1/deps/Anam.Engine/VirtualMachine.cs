namespace Anam.Engine;

/// <summary>Interprets a neuron's program on each incoming spike, without host threads.</summary>
internal sealed class VirtualMachine
{
    private static string Hex(byte[]? code) => code == null ? "" : Convert.ToHexString(code);

    private static bool Valid(byte[]? code, int maximum)
    {
        if (code == null || code.Length == 0 || code.Length > maximum) return false;
        try { new BytecodeVerifier().Verify(code); return true; }
        catch (FormatException) { return false; }
    }

    public ExecutionResult Execute(Neuron neuron, byte incomingValue, int instructionBudget, Action<byte> transmit,
        SpikeKind incomingKind = SpikeKind.Data, bool allowSelfModification = false, LocalHardware? hardware = null, SpikeEnvelopeV2? envelope = null)
    {
        var program = neuron.Program;
        if (program.Length == 0)
        {
            return new ExecutionResult(0, false, null);
        }

        Span<byte> registers = stackalloc byte[8];
        registers.Clear();
        var programCounter = 0;
        var instructions = 0;
        var writes = 0;

        try
        {
            byte Next()
            {
                if (programCounter >= program.Length)
                {
                    throw new InvalidOperationException("Truncated bytecode instruction.");
                }

                return program[programCounter++];
            }

            byte RegisterIndex()
            {
                var index = Next();
                if (index >= 8)
                {
                    throw new InvalidOperationException($"Register index {index} is invalid.");
                }

                return index;
            }

            int JumpTarget()
            {
                var lo = Next();
                var hi = Next();
                var target = lo | (hi << 8);
                if (target >= program.Length)
                {
                    throw new InvalidOperationException($"Jump target {target} is outside the program.");
                }

                return target;
            }

            while (instructions < instructionBudget)
            {
                hardware?.ReserveAudit();
                instructions++;
                var instructionOffset = programCounter;
                hardware?.TraceInstruction?.Invoke(instructionOffset, program[instructionOffset], Convert.ToHexString(registers));
                if (hardware?.LocalOnly == true && NeuralMachine.ForbiddenLocalOpcode((OpCode)program[instructionOffset])) throw new InvalidOperationException("Opcode forbidden by local-v1 contract.");
                switch ((OpCode)Next())
                {
                    case OpCode.LoadIndirect:
                        {
                            var dest = RegisterIndex(); var address = registers[RegisterIndex()];
                            registers[dest] = neuron.Memory[address]; break;
                        }
                    case OpCode.StoreIndirect:
                        {
                            var address = registers[RegisterIndex()]; var value = registers[RegisterIndex()];
                            if (hardware?.TraceIndirectWrites == true)
                                hardware.Audit(instructionOffset, "ram-write", neuron.Id, true,
                                    neuron.Memory[address].ToString("X2"), value.ToString("X2"), address.ToString(System.Globalization.CultureInfo.InvariantCulture));
                            neuron.Memory[address] = value; break;
                        }
                    case OpCode.CircuitBegin:
                        {
                            var address = registers[RegisterIndex()]; var length = registers[RegisterIndex()];
                            var status = RegisterIndex();
                            if (hardware?.InCircuitTrial == true) throw new InvalidOperationException("Nested circuit trial forbidden.");
                            registers[status] = hardware?.CircuitBegin?.Invoke(instructionOffset, address, length) ?? 0;
                            break;
                        }
                    case OpCode.CircuitTrial:
                        {
                            var valid = RegisterIndex(); var score = RegisterIndex();
                            if (hardware?.InCircuitTrial == true) throw new InvalidOperationException("Nested circuit trial forbidden.");
                            var trial = hardware?.CircuitTrial?.Invoke(instructionOffset, instructionBudget - instructions) ?? default;
                            registers[valid] = trial.Valid; registers[score] = trial.Score;
                            instructions += trial.Instructions; break;
                        }
                    case OpCode.CircuitCommit:
                        {
                            var status = RegisterIndex();
                            if (hardware?.InCircuitTrial == true) throw new InvalidOperationException("Nested circuit commit forbidden.");
                            registers[status] = hardware?.CircuitCommit?.Invoke(instructionOffset) ?? 0;
                            break;
                        }
                    case OpCode.CircuitAbort:
                        if (hardware?.InCircuitTrial == true) throw new InvalidOperationException("Nested circuit abort forbidden.");
                        hardware?.CircuitAbort?.Invoke(instructionOffset); break;
                    case OpCode.BeginEdit:
                        if (hardware != null)
                        {
                            hardware.Audit(instructionOffset, "begin", neuron.Id, true, Hex(neuron.Candidate), Hex(program), "Candidate buffer clone");
                            neuron.Candidate = (byte[])program.Clone();
                        }
                        break;
                    case OpCode.AbortEdit:
                        if (hardware != null)
                        {
                            hardware.Audit(instructionOffset, "abort", neuron.Id, true, Hex(neuron.Candidate), "", "Candidate discarded");
                            neuron.Candidate = null;
                        }
                        break;
                    case OpCode.SaveCode:
                        if (hardware != null)
                        {
                            hardware.Audit(instructionOffset, "save", neuron.Id, true, Hex(neuron.SavedProgram), Hex(program), "Reusable code slot");
                            neuron.SavedProgram = (byte[])program.Clone();
                        }
                        break;
                    case OpCode.Stage:
                        {
                            var length = registers[RegisterIndex()];
                            if (hardware != null)
                            {
                                if (length == 0 || length > neuron.Memory.Length || length > hardware.MaximumProgramBytes)
                                    throw new InvalidOperationException("Candidate length outside local capacity.");
                                hardware.Audit(instructionOffset, "stage", neuron.Id, true, Hex(neuron.Candidate), Hex(neuron.Memory[..length]), "Candidate from RAM");
                                neuron.Candidate = neuron.Memory[..length];
                            }
                            break;
                        }
                    case OpCode.Patch:
                        {
                            var address = Next() | (Next() << 8);
                            var value = registers[RegisterIndex()];
                            if (hardware != null)
                            {
                                if (neuron.Candidate == null || address >= neuron.Candidate.Length)
                                    throw new InvalidOperationException("PATCH outside candidate buffer.");
                                var prior = neuron.Candidate[address];
                                hardware.Audit(instructionOffset, "patch", neuron.Id, true, prior.ToString(), value.ToString(), $"candidate address={address}");
                                neuron.Candidate[address] = value;
                            }
                            break;
                        }
                    case OpCode.Trial:
                        {
                            if (hardware?.InCircuitTrial == true) throw new InvalidOperationException("Nested scratch trial forbidden.");
                            var input = registers[RegisterIndex()];
                            var output = RegisterIndex();
                            var status = RegisterIndex();
                            registers[status] = 0;
                            if (hardware == null) break;
                            var candidate = neuron.Candidate;
                            var valid = Valid(candidate, hardware.MaximumProgramBytes);
                            if (valid && instructionBudget - instructions > 0)
                            {
                                var scratch = new Neuron(neuron.Id, neuron.Memory.Length);
                                scratch.Install(candidate!, false, 0);
                                // No hardware capabilities: nested trials, edits, recruitment and real SEND are disabled.
                                var trial = Execute(scratch, input, instructionBudget - instructions, _ => { });
                                instructions += trial.Instructions;
                                valid = !trial.Faulted;
                                registers[output] = scratch.Memory[0];
                            }
                            else valid = false;
                            registers[status] = valid ? (byte)1 : (byte)0;
                            hardware.Audit(instructionOffset, "trial", neuron.Id, valid, "", candidate == null ? "" : Convert.ToHexString(candidate), "Scratch RAM[0]; execution validity, not task reward");
                            break;
                        }
                    case OpCode.Recruit:
                        {
                            var dest = RegisterIndex();
                            registers[dest] = 255;
                            if (hardware == null) break;
                            var valid = Valid(neuron.Candidate, hardware.MaximumProgramBytes);
                            if (valid) registers[dest] = hardware.Recruit(neuron.Candidate!);
                            hardware.Audit(instructionOffset, "recruit", registers[dest], registers[dest] != 255,
                                "", neuron.Candidate == null ? "" : Convert.ToHexString(neuron.Candidate), "Local blank-neuron allocation");
                            break;
                        }
                    case OpCode.Link:
                        {
                            var target = registers[RegisterIndex()];
                            var strength = registers[RegisterIndex()];
                            if (hardware != null) hardware.Link(instructionOffset, target, strength);
                            break;
                        }
                    case OpCode.Commit:
                    case OpCode.RestoreCode:
                        {
                            var restore = (OpCode)program[instructionOffset] == OpCode.RestoreCode;
                            var dest = RegisterIndex();
                            var candidate = restore ? neuron.SavedProgram : neuron.Candidate;
                            var valid = hardware != null && hardware.AllowCommit && Valid(candidate, hardware.MaximumProgramBytes) && (hardware.ValidateCommit?.Invoke(candidate!) ?? true);
                            registers[dest] = valid ? (byte)1 : (byte)0;
                            hardware?.Audit(instructionOffset, restore ? "restore" : "commit", neuron.Id, valid,
                                Convert.ToHexString(program), valid ? Convert.ToHexString(candidate!) : Convert.ToHexString(program),
                                valid ? "Atomic replacement; effective next activation" : "Invalid/missing candidate; active code unchanged");
                            if (valid && !program.SequenceEqual(candidate!)) { neuron.ReplaceProgram(candidate!); writes++; }
                            neuron.Candidate = null;
                            return new ExecutionResult(instructions, false, null, writes);
                        }
                    case OpCode.ReadSource:
                        registers[RegisterIndex()] = envelope?.Source ?? 255;
                        break;
                    case OpCode.ReadCorrelation:
                        registers[RegisterIndex()] = (byte)(envelope?.Correlation ?? 0);
                        registers[RegisterIndex()] = (byte)((envelope?.Correlation ?? 0) >> 8);
                        break;
                    case OpCode.Nop:
                        break;
                    case OpCode.ReadEventKind:
                        registers[RegisterIndex()] = (byte)incomingKind;
                        break;
                    case OpCode.ReadProgramByte:
                        {
                            var dest = RegisterIndex();
                            var lo = Next();
                            var hi = Next();
                            var address = lo | (hi << 8);
                            if (address >= program.Length) throw new InvalidOperationException("Program read out of bounds.");
                            registers[dest] = program[address];
                            break;
                        }
                    case OpCode.WriteImmediate:
                        {
                            var lo = Next();
                            var hi = Next();
                            var source = RegisterIndex();
                            var before = Convert.ToHexString(neuron.Program);
                            if (allowSelfModification && neuron.RewriteImmediate(lo | (hi << 8), registers[source]))
                            {
                                writes++;
                                hardware?.Audit(instructionOffset, "poke", neuron.Id, true, before, Convert.ToHexString(neuron.Program), "CONST immediate write");
                            }
                            break;
                        }
                    case OpCode.ReadSpike:
                        registers[RegisterIndex()] = incomingValue;
                        break;
                    case OpCode.LoadImmediate:
                        {
                            var dest = RegisterIndex();
                            registers[dest] = Next();
                            break;
                        }
                    case OpCode.Move:
                        {
                            var dest = RegisterIndex();
                            registers[dest] = registers[RegisterIndex()];
                            break;
                        }
                    case OpCode.Add:
                        {
                            var dest = RegisterIndex();
                            registers[dest] = unchecked((byte)(registers[dest] + registers[RegisterIndex()]));
                            break;
                        }
                    case OpCode.Subtract:
                        {
                            var dest = RegisterIndex();
                            registers[dest] = unchecked((byte)(registers[dest] - registers[RegisterIndex()]));
                            break;
                        }
                    case OpCode.GreaterThan:
                        {
                            var dest = RegisterIndex();
                            var left = RegisterIndex();
                            var right = RegisterIndex();
                            registers[dest] = (byte)(registers[left] > registers[right] ? 1 : 0);
                            break;
                        }
                    case OpCode.JumpIfZero:
                        {
                            var reg = RegisterIndex();
                            var target = JumpTarget();
                            if (registers[reg] == 0)
                            {
                                programCounter = target;
                            }

                            break;
                        }
                    case OpCode.Jump:
                        programCounter = JumpTarget();
                        break;
                    case OpCode.Transmit:
                        transmit(registers[RegisterIndex()]);
                        break;
                    case OpCode.LoadMemory:
                        {
                            var reg = RegisterIndex();
                            var address = Next();
                            registers[reg] = neuron.Memory[address];
                            break;
                        }
                    case OpCode.StoreMemory:
                        {
                            var address = Next();
                            var reg = RegisterIndex();
                            neuron.Memory[address] = registers[reg];
                            break;
                        }
                    case OpCode.Yield:
                    case OpCode.Halt:
                        return new ExecutionResult(instructions, false, null, writes);
                    default:
                        throw new InvalidOperationException($"Unknown opcode at offset {programCounter - 1}.");
                }
            }

            neuron.Candidate = null;
            return new ExecutionResult(instructions, true, "Per-spike instruction budget exceeded.", writes);
        }
        catch (InvalidOperationException ex)
        {
            neuron.Candidate = null;
            return new ExecutionResult(instructions, true, ex.Message, writes);
        }
        catch (IndexOutOfRangeException)
        {
            neuron.Candidate = null;
            return new ExecutionResult(instructions, true, "Memory access outside allocated neuron RAM.", writes);
        }
    }
}
