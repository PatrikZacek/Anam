namespace Anam.Engine;

public sealed partial class NeuralMachine
{
    private OutputObservationContract? _outputContract;
    private OutputObservation[][] _outputRows = [];
    private ushort[] _outputCorrelations = [];
    private long _observationFaults;
    private long _executionInterruptions;
    private long _observationInterruptions;

    internal void ConfigureOutputObservation(OutputObservationContract contract)
    {
        contract.Validate(_neurons.Length);
        if (_outputContract != null || Options.MemoryBytes < 4) throw new InvalidOperationException("Observation already configured or insufficient RAM.");
        _outputContract = contract with { Endpoints = contract.Endpoints.ToArray() };
        _outputRows = new OutputObservation[contract.Capacity][];
        _outputCorrelations = new ushort[contract.Capacity];
        _observationFaults = _faults;
    }

    /// <summary>Reserves one bounded row before input scheduling. Duplicate or full reservations fail explicitly.</summary>
    public bool BeginOutputObservation(ushort correlation)
    {
        if (_outputContract == null || correlation == 0 || _outputCorrelations.Contains(correlation)) return false;
        var slot = Array.IndexOf(_outputCorrelations, (ushort)0);
        if (slot < 0) return false;
        _outputCorrelations[slot] = correlation;
        _outputRows[slot] = _outputContract.Endpoints.Select(id => new OutputObservation(correlation, id, 0, false, false, true)).ToArray();
        return true;
    }

    /// <summary>Clears bounded observed records; carries no labels, score, code or held-out information.</summary>
    public void ClearOutputObservations()
    {
        Array.Clear(_outputCorrelations); Array.Clear(_outputRows); _observationFaults = _faults; _observationInterruptions = _executionInterruptions;
    }

    /// <summary>Returns configured endpoints in mapping order, with scheduler completion and VM fault status.</summary>
    public OutputObservation[] ReadOutputObservations(ushort correlation)
    {
        var slot = Array.IndexOf(_outputCorrelations, correlation);
        if (correlation == 0 || slot < 0) return [];
        return _outputRows[slot].Select(o => o with { Completed = _queue.Count == 0,
            ExecutionValid = o.ExecutionValid && _faults == _observationFaults && _executionInterruptions == _observationInterruptions }).ToArray();
    }

    private void ObserveOutput(int endpoint, SpikeEnvelopeV2? envelope, bool valid)
    {
        if (_outputContract == null || envelope == null) return;
        var column = Array.IndexOf(_outputContract.Endpoints, endpoint);
        var row = Array.IndexOf(_outputCorrelations, envelope.Value.Correlation);
        if (column < 0 || row < 0) return;
        var ram = _neurons[endpoint].Memory;
        var ready = ram[1] == 1 && (ram[2] | ram[3] << 8) == envelope.Value.Correlation;
        var old = _outputRows[row][column];
        if (!ready) { if (!valid) _outputRows[row][column] = old with { ExecutionValid = false }; return; }
        // An identical repeat is idempotent; conflicting repeats invalidate the observation.
        _outputRows[row][column] = old.Ready
            ? old with { ExecutionValid = old.ExecutionValid && valid && old.Value == ram[0] }
            : old with { Value = ram[0], Ready = true, ExecutionValid = old.ExecutionValid && valid };
    }
}
