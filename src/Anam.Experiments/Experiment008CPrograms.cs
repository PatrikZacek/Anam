namespace Anam.Experiments;

/// <summary>Target-independent, locally executed context-conditioned last-observation rule.</summary>
public static class Experiment008CPrograms
{
    /// <summary>Two executable parameters or two RAM bytes; no association outcomes are installed.</summary>
    public static byte[] Owner(bool data = false)
    {
        string read = data ? "LDR R5 4\nLDR R6 5" : "CONST R5 0\nCONST R6 0";
        string writeA = data ? "STR 4 R4\nHALT" : "BEGIN\nPATCH 2 R4\nCOMMIT R7";
        string writeB = data ? "STR 5 R4\nHALT" : "BEGIN\nPATCH 5 R4\nCOMMIT R7";
        return Experiment008APrograms.Assemble($"""
{read}
CONST R7 1
SOURCE R0
CONST R1 255
SUB R0 R1
JZ R0 clock
SOURCE R0
CONST R1 6
SUB R0 R1
JZ R0 context
SOURCE R0
CONST R1 2
SUB R0 R1
JZ R0 outcome
; Cue identity comes from the physical sensory path, not a host-computed index.
LDR R0 1
JZ R0 end
LDR R0 0
STR 3 R0
CONST R1 3
STR 2 R1
SUB R0 R7
JZ R0 cueA
JZ R6 end
SEND R7
HALT
cueA:
JZ R5 end
SEND R7
HALT
context:
READ R0
CONST R1 1
SUB R0 R1
JZ R0 validContext
CONST R1 1
SUB R0 R1
JZ R0 validContext
; Unsupported context explicitly invalidates the trace; no aliasing into A or B.
CONST R0 0
STR 1 R0
HALT
validContext:
READ R0
STR 0 R0
CONST R0 4
STR 1 R0
HALT
outcome:
LDR R0 2
JZ R0 end
CONST R4 1
JMP update
clock:
LDR R0 1
JZ R0 eligibility
SUB R0 R7
STR 1 R0
eligibility:
LDR R0 2
JZ R0 end
SUB R0 R7
STR 2 R0
JZ R0 expired
HALT
expired:
CONST R4 0
update:
CONST R0 0
STR 2 R0
LDR R0 3
SUB R0 R7
JZ R0 updateA
MOV R6 R4
JMP link
updateA:
MOV R5 R4
link:
CONST R1 5
CONST R2 0
ADD R2 R5
ADD R2 R6
JZ R2 setLink
CONST R2 255
setLink:
LINK R1 R2
LDR R0 3
SUB R0 R7
JZ R0 saveA
{writeB}
saveA:
{writeA}
end: HALT
""");
    }
}
