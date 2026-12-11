namespace Anam.Experiments;

/// <summary>Version 008D-v1: local signed saturating evidence, encoded as signed value plus three.</summary>
public static class Experiment008DPrograms
{
    /// <summary>Builds an owner with two independent executed operands or two local RAM bytes.</summary>
    public static byte[] Owner(string condition)
    {
        bool data = condition == "D";
        string read = data ? "LDR R0 6\nJZ R0 init\nJMP ready\ninit: CONST R0 3\nSTR 4 R0\nSTR 5 R0\nCONST R0 1\nSTR 6 R0\nready: LDR R5 4\nLDR R6 5" : "CONST R5 3\nCONST R6 3";
        string saveA = data ? "STR 4 R4\nHALT" : "BEGIN\nPATCH 2 R4\nCOMMIT R0";
        string saveB = data ? "STR 5 R4\nHALT" : "BEGIN\nPATCH 5 R4\nCOMMIT R0";
        string transition = condition == "L" ? "CONST R4 2\nJZ R3 count\nCONST R4 4\nJMP count" : "JZ R3 negative\nCONST R1 6\nGT R2 R1 R4\nJZ R2 count\nADD R4 R7\nJMP count\nnegative: JZ R4 count\nSUB R4 R7";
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
LDR R0 1
JZ R0 end
LDR R0 0
STR 3 R0
CONST R1 4
STR 2 R1
SUB R0 R7
JZ R0 cueA
MOV R4 R6
JMP predict
cueA: MOV R4 R5
predict: CONST R1 3
GT R2 R4 R1
JZ R2 end
SEND R7
HALT
context: READ R0
SUB R0 R7
JZ R0 valid
SUB R0 R7
JZ R0 valid
CONST R0 0
STR 1 R0
HALT
valid: READ R0
STR 0 R0
CONST R0 4
STR 1 R0
HALT
outcome: LDR R0 2
JZ R0 end
CONST R3 1
JMP update
clock: LDR R0 1
JZ R0 eligibility
SUB R0 R7
STR 1 R0
eligibility: LDR R0 2
JZ R0 end
SUB R0 R7
STR 2 R0
JZ R0 expired
HALT
expired: CONST R3 0
update: CONST R0 0
STR 2 R0
{(condition == "N" ? "HALT" : "")}
LDR R0 3
SUB R0 R7
JZ R0 loadA
MOV R4 R6
JMP transition
loadA: MOV R4 R5
transition:
{transition}
count: LDR R0 7
CONST R1 255
GT R2 R1 R0
JZ R2 save
ADD R0 R7
STR 7 R0
save: LDR R0 3
SUB R0 R7
JZ R0 saveA
{saveB}
saveA:
{saveA}
end: HALT
""");
    }
}
