using Anam.Engine;

namespace Anam.Core;

/// <summary>Validates an untrusted Core proposal without executing host code.</summary>
public sealed class CorePlanCompiler
{
    /// <summary>Compiles a three-neuron distributed circuit under virtual hardware limits.</summary>
    public CompiledCorePlan Compile(CorePlan proposal, SimulationOptions options)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        ArgumentNullException.ThrowIfNull(options);
        if (proposal.Neurons is null || proposal.Connections is null ||
            proposal.Neurons.Count != 3 || proposal.Connections.Count != 2)
        {
            throw new FormatException("Experiment 002 requires exactly three programmed neurons and two directed connections.");
        }

        var programs = new Dictionary<int, byte[]>();
        var assembler = new BytecodeAssembler();
        var verifier = new BytecodeVerifier();
        foreach (var neuron in proposal.Neurons)
        {
            if (neuron is null || neuron.Id < 0 || neuron.Id >= options.NeuronCount ||
                string.IsNullOrWhiteSpace(neuron.Assembly) || neuron.Assembly.Length > 8192)
            {
                throw new FormatException("Invalid neuron ID or assembly text.");
            }

            var compiled = assembler.Assemble(neuron.Assembly, options.MaximumProgramBytes);
            verifier.Verify(compiled);
            if (!programs.TryAdd(neuron.Id, compiled)) throw new FormatException("Neuron IDs must be unique.");
        }

        if (!programs.ContainsKey(proposal.InputNeuron) || !programs.ContainsKey(proposal.OutputNeuron) ||
            proposal.InputNeuron == proposal.OutputNeuron)
        {
            throw new FormatException("Input and output IDs must be distinct programmed neurons.");
        }

        var intermediate = programs.Keys.Single(id => id != proposal.InputNeuron && id != proposal.OutputNeuron);
        var expected = new HashSet<(int, int)>
        {
            (proposal.InputNeuron, intermediate),
            (intermediate, proposal.OutputNeuron)
        };
        foreach (var connection in proposal.Connections)
        {
            if (connection is null || !expected.Remove((connection.From, connection.To)) ||
                connection.Strength != 1f)
            {
                throw new FormatException("Circuit must be input -> intermediate -> output with strength exactly 1.0.");
            }
        }

        if (expected.Count != 0) throw new FormatException("Missing a required synapse in the circuit.");
        return new CompiledCorePlan(proposal, proposal.InputNeuron, intermediate, proposal.OutputNeuron, programs);
    }
}
