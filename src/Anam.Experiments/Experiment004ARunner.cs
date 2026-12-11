using System.Diagnostics;
using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Short preauthored probes of generalized rewriting and local recruitment.</summary>
public sealed class Experiment004ARunner
{
    /// <summary>Runs fixed probes with cancellation; no teacher or model is invoked.</summary>
    public Experiment004AReport Run(CancellationToken cancellationToken = default)
    {
        using var process = Process.GetCurrentProcess();
        var cpu = process.TotalProcessorTime;
        var cases = new List<Experiment004ACase>();
        const string rewrite = "READ R0\nCONST R1 3\noperation: ADD R0 R1\nSTR 0 R0\nBEGIN\nCONST R2 5\nPATCH operation R2\nCOMMIT R7";
        Probe("opcode replacement", rewrite, false, [10,10], [13,7]);
        Probe("frozen programs", rewrite, true, [10,10], [13,13]);
        Probe("invalid candidate rollback", rewrite.Replace("CONST R2 5", "CONST R2 255"), false, [10,10], [13,13]);
        Probe("explicit discard", rewrite.Replace("COMMIT R7", "ABORT\nHALT"), false, [10,10], [13,13]);
        // The constructor itself executes on neuron 0. Host assembly is a disclosed hardware fixture.
        var child = new BytecodeAssembler().Assemble("READ R0\nCONST R1 2\nADD R0 R1\nSTR 0 R0\nHALT");
        var builder = string.Join("\n", child.Select((b,i) => $"CONST R0 {b}\nSTR {i} R0"));
        var source = builder + $"\nCONST R0 {child.Length}\nSTAGE R0\nCONST R0 10\nTRIAL R0 R1 R2\nSTR 254 R1\nSTR 255 R2\nRECRUIT R3\nCONST R4 255\nLINK R3 R4\nSEND R0\nHALT";
        var machine = Make(source, false);
        machine.Environment.Stimulate(0, 10); machine.RunUntil(2, cancellationToken);
        var values = new byte[] {machine.ReadMemory(0)[254], machine.ReadMemory(0)[255], machine.ReadMemory(1)[0]};
        Add("construct, trial, recruit, delegate", machine, values, values.SequenceEqual(new byte[]{12,1,12}) && machine.GetStatistics().Faults == 0,
            "Scratch output=12, valid=1, recruited neuron output=12");
        process.Refresh();
        return new("004A", "Explicitly preauthored hardware fixtures; NOT AI learning", cases.All(c => c.Passed),
            "Tests hardware and executed structural changes only. No evidence of autonomous task adaptation, generalization, or meta-learning.",
            (process.TotalProcessorTime-cpu).TotalMilliseconds, process.PeakWorkingSet64, cases);

        void Probe(string name, string assembly, bool frozen, byte[] inputs, byte[] expected)
        {
            var vm = Make(assembly, frozen); var outputs = new List<byte>();
            foreach (var input in inputs)
            {
                cancellationToken.ThrowIfCancellationRequested();
                vm.Environment.Stimulate(0, input); vm.RunUntil(vm.CurrentTick+1, cancellationToken);
                outputs.Add(vm.ReadMemory(0)[0]);
            }
            Add(name, vm, outputs.ToArray(), outputs.SequenceEqual(expected) && vm.GetStatistics().Faults == 0,
                "Outputs=" + string.Join(",", expected));
        }
        void Add(string name, NeuralMachine vm, byte[] outputs, bool passed, string expectation) => cases.Add(new(name, passed,
            expectation, outputs, vm.GetStatistics(), vm.ActivatedNeurons, vm.ReadAudit(),
            vm.CaptureSnapshot()));
    }

    private static NeuralMachine Make(string source, bool frozen)
    {
        var vm = new NeuralMachine(Experiment004Limits.Options(frozen));
        vm.Core.InstallProgram(0, new BytecodeAssembler().Assemble(source), true, "Preauthored 004A hardware fixture");
        vm.Core.Freeze(); return vm;
    }
}
