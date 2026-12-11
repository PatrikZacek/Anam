using System.Text;
namespace Anam.Experiments;

/// <summary>Assembly-text compiler helpers; all candidate-dependent arithmetic happens later inside the VM.</summary>
internal sealed class Experiment006DVmEmitter
{
    private readonly StringBuilder _text = new();
    private int _labels;
    public void Emit(string text) => _text.AppendLine(text);
    public string Label(string stem) => stem + "_" + _labels++;
    public override string ToString() => _text.ToString();
    public void Set(int address, int value) => Emit($"CONST R0 {value}\nSTR {address} R0");
    public void Copy(int source, int target, int count)
    { for (var i = 0; i < count; i++) Emit($"LDR R0 {source + i}\nSTR {target + i} R0"); }
    public void Increment16(int low, int high)
    {
        var carry = Label("carry"); var end = Label("counted");
        Emit($"LDR R0 {low}\nCONST R1 1\nADD R0 R1\nSTR {low} R0\nJZ R0 {carry}\nJMP {end}\n{carry}: LDR R0 {high}\nADD R0 R1\nSTR {high} R0\n{end}:");
    }
    public void ModAdd(int address, int amount, int modulus = 149)
    {
        var add = Label("mod_add"); var end = Label("mod_done");
        Emit($"LDR R0 {address}\nCONST R1 {modulus - amount}\nGT R2 R1 R0\nJZ R2 {end}_subtract\nJMP {add}\n{end}_subtract: SUB R0 R1\nJMP {end}\n{add}: CONST R1 {amount}\nADD R0 R1\n{end}: STR {address} R0");
    }
    public void DivideR0(int divisor)
    {
        var loop = Label("divide"); var end = Label("divided");
        Emit($"CONST R2 {divisor}\nCONST R1 0\n{loop}: GT R3 R2 R0\nJZ R3 {loop}_subtract\nJMP {end}\n{loop}_subtract: SUB R0 R2\nCONST R3 1\nADD R1 R3\nJMP {loop}\n{end}:");
        // R1 quotient, R0 remainder.
    }
    public void Literal(int value) => Emit($"CONST R0 {value}\nSTI R6 R0\nADD R6 R7");
    public void Operand(int address) => Emit($"LDR R0 {address}\nSTI R6 R0\nADD R6 R7");
    public void Branch()
        => Emit($"LDR R0 232\nADD R0 R0\nADD R0 R0\nCONST R1 {Experiment006SynthesisScaffold.CellStart}\nADD R0 R1\nSTI R6 R0\nADD R6 R7");
}
