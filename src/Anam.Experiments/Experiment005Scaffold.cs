using System.Security.Cryptography;
using Anam.Core;
using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Disclosed Codex-authored finite grammar scaffold, fixed before sealed task generation.</summary>
public sealed class Experiment005Scaffold
{
    /// <summary>Initial left sensor constructor and local search program.</summary>
    public byte[] Left { get; }
    /// <summary>Initial right sensor search and linking program.</summary>
    public byte[] Right { get; }
    /// <summary>Digest of the exact accepted initial code.</summary>
    public string Sha256 { get; }
    /// <summary>Template provenance; byte construction is VM-native, algorithm invention is not claimed.</summary>
    public string Origin { get; } = "Codex-authored preauthored local algorithm, Experiment005Scaffold v1; no live CLI teacher interaction";
    /// <summary>Exact reusable lesson submitted for bounded CLI acceptance or replay.</summary>
    public TeacherLesson Lesson { get; }

    /// <summary>Accepts a validated lesson before freeze; protocol family labels map to left/right roles.</summary>
    public Experiment005Scaffold(TeacherLesson lesson, string origin)
    {
        Lesson = TeacherLessonValidator.Parse(System.Text.Json.JsonSerializer.Serialize(lesson));
        Left = new BytecodeAssembler().Assemble(Lesson.Demonstrations.Single(d => d.Family == "arithmetic").Assembly);
        Right = new BytecodeAssembler().Assemble(Lesson.Demonstrations.Single(d => d.Family == "decision").Assembly);
        Sha256 = Convert.ToHexString(SHA256.HashData(Left.Concat(Right).ToArray()));
        Origin = origin;
    }

    /// <summary>Compiles the reusable scaffold before any sealed task exists.</summary>
    public Experiment005Scaffold()
    {
        var assembler = new BytecodeAssembler();
        var child = assembler.Assemble("""
            LDR R1 200
            JZ R1 first
            READ R0
            LDR R1 201
            ADD R0 R1
            STR 0 R0
            CONST R1 0
            STR 200 R1
            HALT
            first: READ R0
            STR 201 R0
            CONST R1 1
            STR 200 R1
            HALT
            """);
        var construction = string.Join("\n", child.Select((b, i) => $"CONST R0 {b}\nSTR {i} R0")) + $"""

            CONST R0 {child.Length}
            STAGE R0
            CONST R0 1
            TRIAL R0 R1 R2
            JZ R2 done
            RECRUIT R3
            CONST R4 255
            GT R5 R4 R3
            JZ R5 done
            LINK R3 R4
            CONST R0 1
            STR 240 R0
            done: HALT
            """;
        var leftAssembly = Source(1, construction);
        var rightAssembly = Source(4, "CONST R3 1\nCONST R4 255\nLINK R3 R4\nCONST R0 1\nSTR 240 R0\nHALT");
        Lesson = new("anam-teacher-v1", [new("arithmetic", leftAssembly, "Left sensor and VM constructor; protocol label is a role alias in 005"),
            new("decision", rightAssembly, "Right sensor and local search; protocol label is a role alias in 005")],
            "Preauthored finite grammar enumeration, feedback-triggered template construction and structural reuse. Not a learned learning strategy.");
        Left = assembler.Assemble(leftAssembly);
        Right = assembler.Assemble(Source(4, "CONST R3 1\nCONST R4 255\nLINK R3 R4\nCONST R0 1\nSTR 240 R0\nHALT"));
        Sha256 = Convert.ToHexString(SHA256.HashData(Left.Concat(Right).ToArray()));
    }

    private static string Source(int period, string construction) => $"""
        KIND R7
        JZ R7 data
        READ R7
        JZ R7 failure
        HALT
        failure: LDR R7 240
        JZ R7 build
        LDR R0 241
        CONST R1 1
        ADD R0 R1
        STR 241 R0
        CONST R1 {period - 1}
        GT R2 R0 R1
        JZ R2 end
        CONST R0 0
        STR 241 R0
        PEEK R0 threshold
        CONST R1 32
        ADD R0 R1
        CONST R2 128
        GT R2 R0 R2
        JZ R2 keep
        CONST R0 32
        keep: POKE threshold R0
        end: HALT
        data: READ R0
        threshold: CONST R1 32
        GT R0 R0 R1
        CONST R1 1
        ADD R0 R1
        SEND R0
        HALT
        build: {construction}
        """;
}