using Anam.Engine;
using System.Text.Json;
namespace Anam.Experiments;

/// <summary>Bounded phase scheduler and invariant guard; never ranks candidates or computes local credit.</summary>
public sealed class Experiment007GSession
{
    private readonly long _revision;
    private byte[]? _candidate;
    private int _endpoint;
    private string? _probeBase;
    private bool _stopped;
    private int _probeQueries;
    /// <summary>Underlying VM, exposed for read-only diagnostics and negative engineering fixtures.</summary>
    public NeuralMachine Machine {get;}
    /// <summary>Immutable variant identifier.</summary>
    public string Variant {get;}
    /// <summary>Total charged learner activations, including generation and retention.</summary>
    public int Activations {get;private set;}
    /// <summary>Maximum activations independent of target, with at most five per P proposal and final validation.</summary>
    public const int MaximumActivations=1280;
    /// <summary>Creates a guarded session after evaluator-only training setup. Expected labels are not inspected here.</summary>
    public Experiment007GSession(NeuralMachine machine,string variant)
    {
        if(variant is not ("J" or "P" or "O")||!machine.Core.IsFrozen||machine.Options.NeuronCount!=8||machine.Options.MemoryBytes!=256)
            throw new ArgumentException("007G session configuration");
        Machine=machine;Variant=variant;_revision=machine.CircuitTrainingRevision;
        ValidateTopology();
    }
    private void ValidateTopology()
    {
        var links=Machine.CaptureCircuitState(0,1,2,4).IncidentLinks;
        if(links.Length!=4||links.Any(x=>x.Source is not (0 or 2)||x.Target is not (1 or 4)))
            throw new InvalidOperationException("UNSUPPORTED_ENDPOINT_DEPENDENCE");
    }
    /// <summary>Captures the guard and exact VM at a closed-transaction boundary, including after the first probe has been aborted.</summary>
    public Func<Experiment007GSession> CaptureCheckpoint()
    {
        var vm=Machine.CaptureCheckpoint();var variant=Variant;var candidate=_candidate?.ToArray();var endpoint=_endpoint;
        var baseline=_probeBase;var activations=Activations;var stopped=_stopped;var revision=_revision;var queries=_probeQueries;
        return ()=>
        {
            var copy=new Experiment007GSession(vm.Restore(),variant);
            if(copy._revision!=revision)throw new InvalidOperationException("Checkpoint revision");
            copy._candidate=candidate?.ToArray();copy._endpoint=endpoint;copy._probeBase=baseline;copy.Activations=activations;copy._stopped=stopped;copy._probeQueries=queries;return copy;
        };
    }
    /// <summary>Runs one phase. A contract failure stops this session permanently; no partial credit may be consumed afterward.</summary>
    public void Step(CancellationToken cancellation=default)
    {
        if(_stopped)throw new InvalidOperationException("Invalidated 007G session");
        if(Machine.ReadMemory(3)[134]!=0)return;
        try
        {
            cancellation.ThrowIfCancellationRequested();
            if(Machine.CircuitTrainingRevision!=_revision)throw new InvalidOperationException("INVALID_TRAINING_REVISION");
            ValidateTopology();
            var ram=Machine.ReadMemory(3);
            if(ram[153] is not (0 or 3))throw new InvalidOperationException("INVALID_ENDPOINT");
            if(Variant=="P"&&ram[244]==0&&ram[137]!=0)
            {
                var candidate=ram.AsSpan(138+ram[153],3).ToArray();
                var state=JsonSerializer.Serialize(Machine.CaptureCircuitState(0,1,2,4));
                if(_candidate==null){_candidate=candidate;_endpoint=ram[153];_probeBase=state;}
                else if(_endpoint!=ram[153]||!candidate.SequenceEqual(_candidate)||state!=_probeBase)
                    throw new InvalidOperationException("INVALID_PROBE_IDENTITY_OR_BASE");
            }
            else {_candidate=null;_probeBase=null;_probeQueries=0;}
            bool probing=Variant=="P"&&ram[244]==0&&ram[137]==1;
            if(probing&&(_probeQueries>1||ram[154]!=_probeQueries))throw new InvalidOperationException("INVALID_COMPLEMENTARY_PARTNER_ORDER");
            var attempts=Machine.ReadCircuitAudit().Count;
            if(++Activations>MaximumActivations)throw new InvalidOperationException("Activation ceiling");
            var tick=Machine.CurrentTick;var work=Machine.GetStatistics().ExecutedInstructions;
            if(!Machine.Environment.ScheduleV3(3,0,checked((ushort)(tick+1)),tick+1,tick+2))throw new InvalidOperationException("Wake rejected");
            Machine.RunUntil(tick+3,cancellation);
            var stats=Machine.GetStatistics();
            if(stats.Faults!=0||stats.PendingSpikes!=0||stats.ExecutedInstructions-work>8192)throw new InvalidOperationException("Incomplete/faulted activation");
            ram=Machine.ReadMemory(3);
            if(probing)
            {
                var audit=Machine.ReadCircuitAudit();
                if(audit.Count>attempts&&audit[^1].Programs is {Length:2} programs)
                {
                    int endpoint=_endpoint/3;
                    if(programs[endpoint].Target!=(endpoint==0?1:4)||
                        programs[endpoint].CodeHex!=Convert.ToHexString(Experiment006DGrammar.Program(_candidate!.Select(x=>(int)x).ToArray()))||
                        programs[1-endpoint].CodeHex!=Convert.ToHexString(Experiment006DGrammar.Program(121+_probeQueries,0,0)))
                        throw new InvalidOperationException("INVALID_PROBE_PROGRAM_IDENTITY");
                }
                _probeQueries++;
            }
            if(ram[193]+256*ram[194]>256||ram[199]==2)throw new InvalidOperationException("Credit/query contract violation");
        }
        catch{_stopped=true;throw;}
    }
}

