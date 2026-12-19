using System.Globalization;
using System.Text.RegularExpressions;
using Anam.Engine;

namespace Anam.Playground.Circuits;

/// <summary>One node's program after a successful build: bytecode, decoder and a verified source map.</summary>
public sealed record CompiledProgram(
    string NodeId,
    string Source,
    byte[] Bytecode,
    ProgramDecoder Decoder,
    IReadOnlyList<ProgramLine> Lines,
    bool SourceMapVerified);

/// <summary>
/// Compiles designer source with the repository's own <see cref="BytecodeAssembler"/>, restricted to the designer
/// subset, and maps every instruction back to its source line and labels.
/// </summary>
public static partial class CircuitCompiler
{
    public const int MaxProgramBytes = 512;

    /// <summary>The instructions the designer allows, with operands and a one-line reference.</summary>
    public static readonly IReadOnlyList<(string Mnemonic, string Operands, string Meaning)> Reference =
    [
        ("READ", "Rd", "Rd ← the incoming byte"),
        ("CONST", "Rd n", "Rd ← n (0–255)"),
        ("MOV", "Rd Rs", "Rd ← Rs"),
        ("ADD", "Rd Rs", "Rd ← Rd + Rs (wraps at 256)"),
        ("SUB", "Rd Rs", "Rd ← Rd − Rs (wraps at 256)"),
        ("GT", "Rd Ra Rb", "Rd ← 1 if Ra > Rb, else 0 (unsigned)"),
        ("JZ", "Rs label", "jump to label if Rs is 0"),
        ("JMP", "label", "jump to label"),
        ("LDR", "Rd addr", "Rd ← RAM[addr]"),
        ("STR", "addr Rs", "RAM[addr] ← Rs"),
        ("SEND", "Rs", "send Rs on every outgoing wire"),
        ("NOP", "", "do nothing"),
        ("HALT", "", "stop until the next message"),
    ];

    private static readonly Dictionary<string, (OpCode Op, int Length)> Supported = new(StringComparer.Ordinal)
    {
        ["READ"] = (OpCode.ReadSpike, 2), ["CONST"] = (OpCode.LoadImmediate, 3), ["MOV"] = (OpCode.Move, 3),
        ["ADD"] = (OpCode.Add, 3), ["SUB"] = (OpCode.Subtract, 3), ["GT"] = (OpCode.GreaterThan, 4),
        ["JZ"] = (OpCode.JumpIfZero, 4), ["JMP"] = (OpCode.Jump, 3), ["LDR"] = (OpCode.LoadMemory, 3),
        ["STR"] = (OpCode.StoreMemory, 3), ["SEND"] = (OpCode.Transmit, 2), ["NOP"] = (OpCode.Nop, 1),
        ["HALT"] = (OpCode.Halt, 1),
    };

    private static readonly HashSet<string> OtherAssemblerOps = new(StringComparer.Ordinal)
    {
        "CBEGIN", "CTRIAL", "CCOMMIT", "CABORT", "LDI", "STI", "SOURCE", "CORRELATION", "BEGIN", "ABORT", "SAVE",
        "PATCH", "COMMIT", "STAGE", "RECRUIT", "RESTORE", "LINK", "TRIAL", "KIND", "PEEK", "POKE", "YIELD",
    };

    private sealed record Statement(int Line, int Offset, string Mnemonic, string[] Operands, List<string> Labels);

    [GeneratedRegex(@"^Line (\d+): (.*)$", RegexOptions.Singleline)]
    private static partial Regex AssemblerLine();

    /// <summary>Compiles one node. Returns null and appends errors when the program cannot be built.</summary>
    public static CompiledProgram? Compile(string nodeId, string source, List<BuildError> errors)
    {
        int before = errors.Count;
        var statements = Scan(nodeId, source, errors);
        if (errors.Count > before) return null;
        if (statements.Count == 0)
        {
            errors.Add(new(nodeId, null, "The program is empty. Every neuron needs at least one instruction, such as HALT."));
            return null;
        }

        byte[] bytecode;
        try
        {
            bytecode = new BytecodeAssembler().Assemble(source, MaxProgramBytes);
        }
        catch (FormatException e)
        {
            var m = AssemblerLine().Match(e.Message);
            errors.Add(m.Success
                ? new(nodeId, int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), m.Groups[2].Value)
                : new(nodeId, null, e.Message));
            return null;
        }

        ProgramDecoder decoder;
        try { decoder = new ProgramDecoder(bytecode, ProgramDecoder.DesignerSubset); }
        catch (UnsupportedInstructionException e)
        {
            errors.Add(new(nodeId, statements.FirstOrDefault(s => s.Offset == e.Pc)?.Line, e.Message));
            return null;
        }

        var (lines, verified) = MapSource(decoder, statements);
        return new CompiledProgram(nodeId, source, bytecode, decoder, lines, verified);
    }

    /// <summary>
    /// Reads the source the way <see cref="BytecodeAssembler"/> does (semicolon comments, one label per line,
    /// commas as separators) to find each instruction's line, offset and labels, and to reject unsupported operations.
    /// </summary>
    private static List<Statement> Scan(string nodeId, string source, List<BuildError> errors)
    {
        var result = new List<Statement>();
        var pending = new List<string>();
        int offset = 0;
        var lines = source.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            var raw = lines[i];
            int comment = raw.IndexOf(';');
            var line = (comment >= 0 ? raw[..comment] : raw).Trim();
            if (line.Length == 0) continue;
            int colon = line.IndexOf(':');
            if (colon >= 0)
            {
                var label = line[..colon].Trim();
                if (label.Length > 0) pending.Add(label);
                line = line[(colon + 1)..].Trim();
                if (line.Length == 0) continue;
            }
            var parts = line.Replace(',', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var mnemonic = parts[0].ToUpperInvariant();
            if (!Supported.TryGetValue(mnemonic, out var info))
            {
                errors.Add(new(nodeId, i + 1, OtherAssemblerOps.Contains(mnemonic)
                    ? $"{mnemonic} is an Anam instruction, but Circuit Designer does not support it. See the instruction reference."
                    : $"Unknown instruction '{parts[0]}'."));
                continue;
            }
            result.Add(new Statement(i + 1, offset, mnemonic, parts[1..], [.. pending]));
            pending.Clear();
            offset += info.Length;
        }
        return result;
    }

    /// <summary>
    /// Attaches source lines and labels to decoded instructions, but only after checking the scan against the bytecode:
    /// same instruction boundaries, same opcodes, and every jump landing where its label says.
    /// </summary>
    private static (IReadOnlyList<ProgramLine> Lines, bool Verified) MapSource(ProgramDecoder decoder, List<Statement> statements)
    {
        var decoded = decoder.Lines;
        bool ok = decoded.Count == statements.Count;
        var labelAt = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in statements) foreach (var l in s.Labels) labelAt[l] = s.Offset;
        for (int i = 0; ok && i < statements.Count; i++)
        {
            var s = statements[i];
            ok = decoded[i].Pc == s.Offset && decoder.OpAt(s.Offset) == Supported[s.Mnemonic].Op;
            if (ok && s.Mnemonic is "JZ" or "JMP")
                ok = labelAt.TryGetValue(s.Operands[^1], out var target) && decoder.JumpTargetAt(s.Offset) == target;
        }
        if (!ok) return (decoded, false);
        return (decoded.Select((l, i) => l with { SourceLine = statements[i].Line, Labels = statements[i].Labels.ToArray() }).ToArray(), true);
    }
}
