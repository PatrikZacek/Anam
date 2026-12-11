using Anam.Engine;
namespace Anam.Experiments;
/// <summary>Developer-declared local rules; all online decisions execute as VM instructions.</summary>
public static class Experiment008APrograms
{
    /// <summary>Assembles a small program using the existing ISA.</summary>
    public static byte[] Assemble(string source) => new BytecodeAssembler().Assemble(source,4096);
    /// <summary>Exact forwarding, including zero payloads.</summary>
    public static byte[] Relay() => Assemble("READ R0\nSEND R0\nHALT");
    /// <summary>Readout stores the last payload and a saturating count. It never provides feedback.</summary>
    public static byte[] Readout() => Assemble("READ R0\nSTR 0 R0\nLDR R1 1\nCONST R2 255\nGT R3 R2 R1\nJZ R3 end\nCONST R2 1\nADD R1 R2\nSTR 1 R1\nend: HALT");
    /// <summary>TTL=3 clock pulses, score 0..4, update every four pulses with one window cooldown.</summary>
    public static byte[] Sequence(byte outcome, byte readout, bool dataReference = false)
    {
        string threshold = dataReference ? "LDR R0 5\nJZ R0 init\nJMP ready\ninit: CONST R0 4\nSTR 4 R0\nCONST R0 1\nSTR 5 R0\nready: LDR R6 4" : "CONST R6 4";
        string change = dataReference ? "STR 4 R6\nHALT" : "BEGIN\nPATCH 2 R6\nCOMMIT R7";
        return Assemble($"""
{threshold}
CONST R7 1
SOURCE R0
CONST R1 255
SUB R0 R1
JZ R0 clock
SOURCE R0
CONST R1 {outcome}
SUB R0 R1
JZ R0 outcome
; Own cue, arriving only through the declared relay.
CONST R0 3
STR 0 R0
GT R1 R0 R6
JZ R1 end
SEND R0
HALT
outcome:
LDR R0 0
JZ R0 end
CONST R0 0
STR 0 R0
LDR R0 1
CONST R1 4
GT R2 R1 R0
JZ R2 end
ADD R0 R7
STR 1 R0
HALT
clock:
LDR R0 0
JZ R0 window
SUB R0 R7
STR 0 R0
JZ R0 expire
JMP window
expire:
LDR R0 1
JZ R0 window
SUB R0 R7
STR 1 R0
window:
LDR R0 2
ADD R0 R7
CONST R1 4
GT R2 R1 R0
STR 2 R0
JZ R2 boundary
HALT
boundary:
CONST R0 0
STR 2 R0
LDR R1 3
JZ R1 adapt
STR 3 R0
HALT
adapt:
STR 3 R7
LDR R0 1
CONST R6 4
SUB R6 R0
CONST R1 1
GT R2 R0 R1
CONST R3 {readout}
CONST R4 0
JZ R2 link
CONST R4 255
link:
LINK R3 R4
{change}
end: HALT
""");
    }
    /// <summary>Homeostatic output-count rule; threshold 1..5, four clocks/window, alternating cooldown.</summary>
    public static byte[] Homeostasis() => Assemble("""
CONST R6 3
CONST R7 1
READ R0
JZ R0 clock
GT R1 R0 R6
JZ R1 end
SEND R0
LDR R1 0
CONST R2 255
GT R3 R2 R1
JZ R3 end
ADD R1 R7
STR 0 R1
HALT
clock:
LDR R0 2
ADD R0 R7
STR 2 R0
CONST R1 4
GT R2 R1 R0
JZ R2 boundary
HALT
boundary:
CONST R0 0
STR 2 R0
LDR R1 3
JZ R1 adapt
STR 3 R0
STR 0 R0
HALT
adapt:
STR 3 R7
LDR R1 0
STR 0 R0
CONST R2 2
GT R3 R1 R2
JZ R3 low
CONST R2 5
GT R3 R2 R6
JZ R3 end
ADD R6 R7
JMP commit
low:
JZ R1 lower
HALT
lower:
GT R3 R6 R7
JZ R3 end
SUB R6 R7
commit:
BEGIN
PATCH 2 R6
COMMIT R5
end: HALT
""");
    /// <summary>Mechanical known ADD-to-SUB transition after two own observations, not algorithm discovery.</summary>
    public static byte[] Structural() => Assemble($"""
READ R0
CONST R1 3
ADD R0 R1
STR 0 R0
LDR R2 1
CONST R3 2
GT R4 R3 R2
JZ R4 end
CONST R3 1
ADD R2 R3
STR 1 R2
CONST R3 2
SUB R2 R3
JZ R2 edit
HALT
edit:
BEGIN
CONST R0 {(byte)OpCode.Subtract}
PATCH 5 R0
COMMIT R7
end: HALT
""");
}
