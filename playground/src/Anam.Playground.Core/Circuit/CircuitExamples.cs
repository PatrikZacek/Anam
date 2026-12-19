namespace Anam.Playground.Circuits;

/// <summary>
/// The gallery. All logic lives in the neuron programs; the page only sends bytes and shows what the machine recorded.
/// Every example is checked against the real VM in Anam.Playground.Tests.
/// </summary>
public static class CircuitExamples
{
    public const string Relay = "READ R0\nSEND R0\nHALT\n";
    public static string Threshold(int k) => $"READ R0\nCONST R1 {k}\nGT R2 R0 R1\nSEND R2\nHALT\n";
    public const string Lamp = "READ R0\nSTR 0 R0\nHALT\n";

    public static CircuitDesign ThresholdCircuit() => new(CircuitDesign.CurrentVersion, "Threshold",
        [
            new("relay", "Relay", Relay, 80, 160),
            new("threshold", "Threshold", Threshold(7), 360, 160),
            new("lamp", "Lamp", Lamp, 640, 160, Watch: 0, Display: "lamp"),
        ],
        [new("relay", "threshold"), new("threshold", "lamp")],
        "relay",
        new("threshold", "Send 7 through the circuit. Can you make the lamp turn on without changing the input?",
            [7, 0, 8, 255], "Threshold sends 1 only when its input is greater than the number in CONST R1."));

    public static CircuitDesign FanOut() => new(CircuitDesign.CurrentVersion, "Fan-out",
        [
            new("relay", "Relay", Relay, 60, 170),
            new("low", "Above 3", Threshold(3), 330, 60),
            new("high", "Above 7", Threshold(7), 330, 280),
            new("lampLow", "Lamp A", Lamp, 600, 60, Watch: 0, Display: "lamp"),
            new("lampHigh", "Lamp B", Lamp, 600, 280, Watch: 0, Display: "lamp"),
        ],
        [new("relay", "low"), new("relay", "high"), new("low", "lampLow"), new("high", "lampHigh")],
        "relay",
        new("fan-out", "One SEND, two wires. Which lamps light up for 5?", [5, 2, 9],
            "Both thresholds receive the same 5 in the same tick. The machine runs them one after the other, in a fixed order."));

    public const string AndSource = """
        ; AND with memory. Send A, then B (0 or 1 each).
        ; RAM[0] holds A. RAM[1] is the phase: 0 = waiting for A, 1 = waiting for B.
        ; Registers start at zero on every message, so anything kept between messages lives in RAM.
                READ R0
                LDR R1 1
                JZ R1 first
                LDR R2 0        ; this is B: fetch A
                CONST R3 0
                STR 1 R3        ; back to waiting for A
                JZ R2 zero
                JZ R0 zero
                CONST R4 1
                SEND R4         ; A and B were both nonzero
                HALT
        zero:   SEND R3         ; R3 is 0
                HALT
        first:  STR 0 R0        ; this is A: remember it
                CONST R1 1
                STR 1 R1        ; now waiting for B
                HALT
        """;

    public static CircuitDesign AndWithMemory() => new(CircuitDesign.CurrentVersion, "AND with memory",
        [
            new("and", "AND", AndSource, 200, 160, Watch: 1, Display: "number", Cells: new() { [0] = "A", [1] = "phase" }),
            new("lamp", "Lamp", Lamp, 520, 160, Watch: 0, Display: "lamp"),
        ],
        [new("and", "lamp")],
        "and",
        new("and", "Send A, then B. When does the lamp turn on?", [1, 1, 1, 0, 0, 1, 0, 0],
            "Registers are cleared each time a message arrives. Only RAM remembers that A came first.",
            "Send two bytes per question: first A, then B (0 or 1). The AND neuron answers only after B."));

    public const string AdaptiveSource = """
        ; A simple last-observation rule, written for this playground.
        ; It is not Adam's learning-to-learn program.
        ; Inputs: 0 or 1 = ask about cue 0 or cue 1.  2 or 3 = the answer was 0 or 1.
        ; RAM[0], RAM[1]: last answer seen for cue 0 and cue 1. RAM[2]: pending cue + 1 (0 = none).
                READ R0
                CONST R1 3
                GT R2 R0 R1
                JZ R2 known
                HALT            ; inputs above 3 mean nothing here
        known:  CONST R1 1
                GT R2 R0 R1
                JZ R2 cue       ; 0 or 1: a question
                CONST R1 2
                SUB R0 R1       ; 2 or 3: R0 = the observed answer
                LDR R3 2
                JZ R3 none      ; an answer with no question pending is ignored
                CONST R1 0
                STR 2 R1        ; nothing pending any more
                CONST R1 1
                SUB R3 R1       ; R3 = which cue was asked
                JZ R3 store0
                STR 1 R0        ; remember the answer for cue 1
                HALT
        store0: STR 0 R0        ; remember the answer for cue 0
                HALT
        none:   HALT
        cue:    MOV R3 R0
                CONST R1 1
                ADD R3 R1
                STR 2 R3        ; remember which cue is pending
                JZ R0 ask0
                LDR R4 1
                SEND R4         ; predict: last answer for cue 1
                HALT
        ask0:   LDR R4 0
                SEND R4         ; predict: last answer for cue 0
                HALT
        """;

    public static CircuitDesign Adaptive() => new(CircuitDesign.CurrentVersion, "Adaptive neuron",
        [
            new("learner", "Learner", AdaptiveSource, 200, 160, Watch: 0, Display: "number",
                Cells: new() { [0] = "answer for cue 0", [1] = "answer for cue 1", [2] = "pending cue + 1" }),
            new("prediction", "Prediction", Lamp, 520, 160, Watch: 0, Display: "number"),
        ],
        [new("learner", "prediction")],
        "learner",
        new("adaptive", "Ask about cue 0, then tell it the answer. Does the next prediction change?", [0, 3, 0, 2, 0],
            "A last-observation rule written for this playground. It is separate from Adam's learning-to-learn study. The program never changes; only RAM does.",
            "0 or 1 asks about a cue and gets a prediction. 2 or 3 reports that the answer was 0 or 1, and sends nothing."));

    public static IReadOnlyList<CircuitDesign> All() => [ThresholdCircuit(), FanOut(), AndWithMemory(), Adaptive()];
}
