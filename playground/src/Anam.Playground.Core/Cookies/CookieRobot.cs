using System.Globalization;
using Anam.Engine;

namespace Anam.Playground.Cookies;

/// <summary>
/// One recorded activation of a robot's neuron, captured at a drained boundary: program and RAM before and after,
/// the machine's own activation row and any edit rows it wrote.
/// </summary>
internal sealed record Activation(
    int Id, string Kind, int Input, long Tick, int Instructions, bool Faulted, string? Fault,
    byte[] ProgramBefore, byte[] ProgramAfter, byte[] RamBefore, byte[] RamAfter, MachineAuditEntry[] Rows);

/// <summary>One PATCH the neuron recorded: where it wrote in its private candidate, and what was there before.</summary>
public sealed record PatchRow(int Pc, int Address, int Before, int After);

/// <summary>
/// What one verdict did to the program, from the machine's records.
/// <para><see cref="Outcome"/>: <c>approved</c> (right: no edit), <c>replaced</c> (a changed program was committed),
/// <c>identical</c> (the commit was accepted but changed nothing), <c>declined</c> (the machine refused the commit;
/// the program is unchanged), <c>exhausted</c> (the slot already held SUB, so no candidate was made).</para>
/// </summary>
public sealed record EditRecord(
    int Id, int ActivationId, string Outcome, int Token, int Slot,
    string OldBytes, string ProposedBytes, string CommittedBytes,
    SlotOp OldOp, SlotOp? ProposedOp, SlotOp NewOp,
    int Actor, int? BeginPc, IReadOnlyList<PatchRow> Patches, int? CommitPc, bool? CommitAccepted,
    long Tick, int[] ChangedAddresses, string ProgramBefore, string ProgramAfter);

/// <summary>
/// One independent robot: a machine with a single programmed neuron running Pip's fixture. Every input is delivered
/// with the environment port and drained before the next, so each activation is captured at a clean boundary.
/// </summary>
internal sealed class CookieRobot
{
    public const int Neuron = 0;
    public const int AuditLimit = 20_000;
    /// <summary>Headroom an order cycle needs: three data events and a verdict, each checked for budget + 2 rows.</summary>
    public const int CycleHeadroom = 4 * (Budget + 2) + 16;
    private const int Budget = 128;

    private readonly List<Activation> activations;
    private int auditSeen;

    public NeuralMachine Machine { get; }
    public bool Editable { get; }
    public bool WritesFrozen { get; }

    private CookieRobot(byte[] program, bool editable, bool writesFrozen, string provenance, List<Activation> log)
    {
        Editable = editable;
        WritesFrozen = writesFrozen;
        activations = log;
        Machine = new NeuralMachine(Options(editable, writesFrozen));
        Machine.Core.InstallProgram(Neuron, program, pinned: true, provenance);
        Machine.Core.Freeze();
        auditSeen = Machine.ReadAudit().Count;
    }

    /// <summary>
    /// A fresh robot: one neuron, 256 bytes of RAM, a 512-byte program cap and 128 instructions per activation. Legacy
    /// events, no decay, no reinforcement, no structural plasticity, generalized editing on. Only an editable robot may
    /// commit. <paramref name="writesFrozen"/> also freezes programs (a robot that is given a book to read, not edit).
    /// Activations are appended to <paramref name="log"/> so a session can keep one numbering across new days.
    /// </summary>
    public static CookieRobot Create(byte[] program, bool editable, string provenance, bool writesFrozen = false, List<Activation>? log = null)
    {
        if (editable && writesFrozen) throw new ArgumentException("An editable robot cannot have frozen programs.");
        CookieProgram.Slots(program, program.Length == CookieProgram.OneSlot.Length && IsOneSlot(program) ? CookieProgram.OneSlot : CookieProgram.Factory);
        return new CookieRobot(program, editable, writesFrozen, provenance, log ?? []);
    }

    private static bool IsOneSlot(byte[] program)
    {
        for (int i = 0; i < program.Length; i++)
            if (!CookieProgram.InSlot(i) && program[i] != CookieProgram.OneSlot[i]) return false;
        return true;
    }

    public static SimulationOptions Options(bool editable, bool writesFrozen) => new()
    {
        NeuronCount = 1,
        MemoryBytes = 256,
        MaximumProgramBytes = 512,
        InstructionBudget = Budget,
        DecayPerTick = 0,
        ReinforcementPerSpike = 0,
        StructuralPlasticityEnabled = false,
        GeneralizedEditingEnabled = true,
        SelfModificationEnabled = editable,
        FrozenProgramsAndSynapses = writesFrozen,
        SpikeProtocolV2 = false,
        LocalPlasticityV1 = false,
        AuditEnabled = true,
        MaximumAuditRecords = AuditLimit,
        MaximumPendingEvents = 8,
        MaximumEventsPerRun = 8,
    };

    public byte[] Program => Machine.ReadProgram(Neuron);
    public byte[] Ram => Machine.ReadMemory(Neuron);
    public int AuditRows => auditSeen;
    public bool HasHeadroom => auditSeen + CycleHeadroom <= AuditLimit;
    public IReadOnlyList<Activation> Activations => activations;

    /// <summary>Delivers one input and drains it. Throws if the machine does not end quiescent with one activation.</summary>
    public Activation Deliver(string kind, int value)
    {
        if (Machine.GetStatistics().PendingSpikes != 0) throw new InvalidOperationException("The machine was not quiescent before an input.");
        var programBefore = Program;
        var ramBefore = Ram;
        if (kind == "verdict") Machine.Environment.DeliverFeedback(Neuron, value == 1);
        else Machine.Environment.Stimulate(Neuron, checked((byte)value));
        Machine.RunUntil(Machine.CurrentTick + 1);
        if (Machine.GetStatistics().PendingSpikes != 0) throw new InvalidOperationException("The machine did not drain after an input.");

        var all = Machine.ReadAudit();
        var rows = all.Skip(auditSeen).ToArray();
        auditSeen = all.Count;
        var row = rows.SingleOrDefault(r => r.Operation == "activation" && r.Actor == Neuron)
            ?? throw new InvalidOperationException("The machine recorded no activation for this input.");
        int instructions = 0;
        string? fault = null;
        foreach (var part in row.Detail.Split(';'))
        {
            if (part.StartsWith("instructions=", StringComparison.Ordinal)) instructions = int.Parse(part.AsSpan(13), CultureInfo.InvariantCulture);
            if (part.StartsWith("fault=", StringComparison.Ordinal) && part.Length > 6) fault = part[6..];
        }
        var activation = new Activation(activations.Count + 1, kind, value, row.Tick, instructions, !row.Success, fault,
            programBefore, Program, ramBefore, Ram, rows);
        activations.Add(activation);
        return activation;
    }

    /// <summary>Classifies what a verdict activation did to the program, checking the records against each other.</summary>
    public static EditRecord Classify(int id, Activation verdict, int token)
    {
        var rows = verdict.Rows.Where(r => r.Origin == "Neuron" && r.Actor == Neuron).ToArray();
        var begin = rows.SingleOrDefault(r => r.Operation == "begin");
        var commit = rows.SingleOrDefault(r => r.Operation == "commit");
        var patches = rows.Where(r => r.Operation == "patch").Select(r => new PatchRow(r.InstructionOffset,
            int.Parse(r.Detail.AsSpan(r.Detail.IndexOf('=') + 1), CultureInfo.InvariantCulture),
            int.Parse(r.Before, CultureInfo.InvariantCulture), int.Parse(r.After, CultureInfo.InvariantCulture))).ToArray();
        if (rows.Any(r => r.Operation is not ("begin" or "patch" or "commit")))
            throw new InvalidOperationException("The verdict wrote an edit record this lesson does not expect.");

        int slot = CookieProgram.SlotOf(token);
        var before = verdict.ProgramBefore;
        var oldOp = CookieProgram.Read(before, slot) ?? throw new InvalidOperationException("The slot held an unknown instruction.");
        string Slice(byte[] p) => CookieProgram.Hex(p, slot, 3);

        if (verdict.Input == 1 || begin is null)
        {
            if (begin is not null || commit is not null || patches.Length > 0 || !before.SequenceEqual(verdict.ProgramAfter))
                throw new InvalidOperationException("The records of this verdict do not agree with the program.");
            string outcome = verdict.Input == 1 ? "approved" : "exhausted";
            if (outcome == "exhausted" && oldOp != SlotOp.Subtract)
                throw new InvalidOperationException("Pip stopped without a candidate although the page had one left to try.");
            return new EditRecord(id, verdict.Id, outcome, token, slot, Slice(before), Slice(before), Slice(before), oldOp, null, oldOp,
                Neuron, null, [], null, null, verdict.Tick, [], CookieProgram.Hex(before), CookieProgram.Hex(verdict.ProgramAfter));
        }

        if (commit is null) throw new InvalidOperationException("A candidate was started but never offered for commit.");
        if (patches.Any(p => !(p.Address >= slot && p.Address < slot + 3)))
            throw new InvalidOperationException("Pip wrote outside the page of the last order.");
        var proposed = Convert.FromHexString(begin.After);
        if (!proposed.SequenceEqual(before)) throw new InvalidOperationException("The candidate did not start as a copy of the active program.");
        foreach (var p in patches)
        {
            if (proposed[p.Address] != p.Before) throw new InvalidOperationException("A patch record disagrees with the candidate it changed.");
            proposed[p.Address] = (byte)p.After;
        }
        bool accepted = commit.Success;
        var committed = accepted ? proposed : before;
        if (!Convert.FromHexString(commit.After).SequenceEqual(committed) || !verdict.ProgramAfter.SequenceEqual(committed))
            throw new InvalidOperationException("The commit record disagrees with the program the machine now runs.");
        CookieProgram.Slots(verdict.ProgramAfter, IsOneSlot(verdict.ProgramAfter) ? CookieProgram.OneSlot : CookieProgram.Factory);

        var changed = Enumerable.Range(0, before.Length).Where(i => before[i] != proposed[i]).ToArray();
        string result = !accepted ? "declined" : changed.Length == 0 ? "identical" : "replaced";
        return new EditRecord(id, verdict.Id, result, token, slot, Slice(before), Slice(proposed), Slice(committed),
            oldOp, CookieProgram.Read(proposed, slot), CookieProgram.Read(committed, slot) ?? oldOp,
            commit.Actor, begin.InstructionOffset, patches, commit.InstructionOffset, accepted, verdict.Tick, changed,
            CookieProgram.Hex(before), CookieProgram.Hex(verdict.ProgramAfter));
    }
}

/// <summary>One reconstructed instruction: its address, text, plain meaning and what it did this time.</summary>
public sealed record ReplayStep(int Pc, string Text, string Plain, string Did);

/// <summary>
/// An activation's instruction path, reconstructed by re-running the recorded program over the recorded RAM. This
/// lesson's machine profile records activations and edits but no instruction rows, so the path is never shown as
/// recorded. It is shown only when it reproduces every recorded effect: the instruction count, RAM after, and each
/// BEGIN, PATCH and COMMIT row with its address and value.
/// </summary>
public sealed record Reconstruction(bool Verified, string Status, IReadOnlyList<ReplayStep> Steps, int Instructions, string? Mismatch);

internal static class CookieReplay
{
    public static Reconstruction Rebuild(Activation a)
    {
        var program = a.ProgramBefore;
        var ram = a.RamBefore.ToArray();
        var r = new int[8];
        var steps = new List<ReplayStep>();
        var plain = CookieProgram.Lines(program).ToDictionary(l => l.Pc, l => l.Plain);
        var patches = new List<(int Pc, int Address, int Value)>();
        int? beginPc = null, commitPc = null;
        bool feedback = a.Kind == "verdict";
        int pc = 0, count = 0;
        bool ended = false;
        try
        {
            while (!ended && count < 128)
            {
                var op = (OpCode)program[pc];
                int width = BytecodeVerifier.Width(op);
                var x = program.AsSpan(pc + 1, width - 1).ToArray();
                int next = pc + width;
                string did;
                int Addr(int k) => x[k] | (x[k + 1] << 8);
                switch (op)
                {
                    case OpCode.ReadEventKind: r[x[0]] = feedback ? 1 : 0; did = feedback ? $"R{x[0]} ← 1: a verdict" : $"R{x[0]} ← 0: an order message"; break;
                    case OpCode.ReadSpike: r[x[0]] = a.Input; did = $"R{x[0]} ← {a.Input}"; break;
                    case OpCode.LoadImmediate: r[x[0]] = x[1]; did = $"R{x[0]} ← {x[1]}"; break;
                    case OpCode.LoadMemory: r[x[0]] = ram[x[1]]; did = $"R{x[0]} ← RAM[{x[1]}] = {ram[x[1]]}"; break;
                    case OpCode.StoreMemory: did = $"RAM[{x[0]}] ← R{x[1]} = {r[x[1]]}"; ram[x[0]] = (byte)r[x[1]]; break;
                    case OpCode.Add: did = $"R{x[0]} ← {r[x[0]]} + {r[x[1]]} = {(r[x[0]] + r[x[1]]) & 255}"; r[x[0]] = (r[x[0]] + r[x[1]]) & 255; break;
                    case OpCode.Subtract: did = $"R{x[0]} ← {r[x[0]]} − {r[x[1]]} = {(r[x[0]] - r[x[1]]) & 255}"; r[x[0]] = (r[x[0]] - r[x[1]]) & 255; break;
                    case OpCode.GreaterThan: r[x[0]] = r[x[1]] > r[x[2]] ? 1 : 0; did = $"Is {r[x[1]]} > {r[x[2]]}? {(r[x[0]] == 1 ? "Yes" : "No")}"; break;
                    case OpCode.JumpIfZero:
                        if (r[x[0]] == 0) { next = Addr(1); did = $"R{x[0]} is 0: jump to @{next}"; }
                        else did = $"R{x[0]} is {r[x[0]]}: continue";
                        break;
                    case OpCode.Jump: next = Addr(0); did = $"Jump to @{next}"; break;
                    case OpCode.Nop: did = "Nothing"; break;
                    case OpCode.ReadProgramByte: r[x[0]] = program[Addr(1)]; did = $"R{x[0]} ← byte {Addr(1)} = {program[Addr(1)]:X2}"; break;
                    case OpCode.BeginEdit: beginPc = pc; did = "Private copy started"; break;
                    case OpCode.Patch: patches.Add((pc, Addr(0), r[x[2]])); did = $"Copy byte {Addr(0)} ← {r[x[2]]:X2}"; break;
                    case OpCode.Commit: commitPc = pc; ended = true; did = "Offered the copy for installation"; break;
                    case OpCode.Halt: ended = true; did = "Stop"; break;
                    default: return Fail(steps, count, $"Byte {pc}: {op} is not part of this lesson's program.");
                }
                steps.Add(new ReplayStep(pc, CookieProgram.Text(op, x), plain[pc], did));
                count++;
                pc = next;
            }
        }
        catch (Exception e) when (e is IndexOutOfRangeException or ArgumentOutOfRangeException)
        {
            return Fail(steps, count, "The reconstruction ran outside the program.");
        }

        if (a.Faulted) return Fail(steps, count, "The machine recorded a fault; the path is not reconstructed.");
        if (!ended) return Fail(steps, count, "The reconstruction did not reach HALT or COMMIT within the budget.");
        if (count != a.Instructions) return Fail(steps, count, $"The machine ran {a.Instructions} instructions; the reconstruction ran {count}.");
        if (!ram.AsSpan().SequenceEqual(a.RamAfter)) return Fail(steps, count, "The reconstruction does not reproduce RAM after the activation.");
        var rows = a.Rows.Where(row => row.Origin == "Neuron" && row.Actor == CookieRobot.Neuron).ToArray();
        var recordedBegin = rows.Where(row => row.Operation == "begin").Select(row => row.InstructionOffset).ToArray();
        var recordedCommit = rows.Where(row => row.Operation == "commit").Select(row => row.InstructionOffset).ToArray();
        var recordedPatches = rows.Where(row => row.Operation == "patch").Select(row => (row.InstructionOffset,
            int.Parse(row.Detail.AsSpan(row.Detail.IndexOf('=') + 1), CultureInfo.InvariantCulture), int.Parse(row.After, CultureInfo.InvariantCulture))).ToArray();
        if (!recordedBegin.SequenceEqual(beginPc is int b ? [b] : Array.Empty<int>())
            || !recordedCommit.SequenceEqual(commitPc is int c ? [c] : Array.Empty<int>())
            || !recordedPatches.SequenceEqual(patches))
            return Fail(steps, count, "The reconstruction does not match the recorded BEGIN, PATCH and COMMIT rows.");
        return new Reconstruction(true, "verified", steps, count, null);
    }

    private static Reconstruction Fail(List<ReplayStep> steps, int count, string why) => new(false, "inconsistent", [], count, why);
}
