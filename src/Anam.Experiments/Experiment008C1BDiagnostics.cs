using System.Security.Cryptography;
using System.Text.Json;
using Anam.Engine;

namespace Anam.Experiments;

/// <summary>Read-only diagnostic scheduling; all learner programs and training APIs are unchanged.</summary>
public static class Experiment008C1BDiagnostics
{
    /// <summary>Hash of all externally visible training state, permissions and audit, streamed into SHA-256.</summary>
    public static string Fingerprint(NeuralMachine m)
    {
        using var sha = SHA256.Create(); using var sink = new CryptoStream(Stream.Null, sha, CryptoStreamMode.Write);
        JsonSerializer.Serialize(sink, new { state = m.CaptureProtocolSnapshot(), local = m.ReadLocalPlasticityState(), audit = m.ReadAudit() });
        sink.FlushFinalBlock(); return Convert.ToHexString(sha.Hash!);
    }
    /// <summary>Last possible relevant tick: four context clock pulses, three eligibility pulses, and relay drain.</summary>
    public static long End(long contextTick, long cueTick) => Math.Max(Math.Max(((contextTick + 1) / 4 + 4) * 4, ((cueTick + 1) / 4 + 3) * 4), cueTick + 3);
    /// <summary>Strict prediction classifier retaining missing, late and invalid/ambiguous responses.</summary>
    public static string Classify(long[] outputs, long cueTick, long revealTick, bool hasCue)
    {
        if (outputs.Length == 0) return "none";
        if (!hasCue || outputs.Length != 1 || outputs[0] <= cueTick) return "invalid";
        return outputs[0] < revealTick ? "positive" : "late";
    }
    /// <summary>Observes an already detached clone until both traces expire, optionally retaining the legacy window for equivalence tests.</summary>
    public static object Run(NeuralMachine clone, int context, int cue, int phase, int gap, int outcomeGap,
        string category, string label, Experiment008C1BWork work, Experiment008C1BTrace trace, bool legacy = false, bool distractor = false, bool reordered = false)
    {
        long start = clone.CurrentTick, contextTick = start + 1 + phase, cueTick = contextTick + gap;
        if (reordered) (contextTick, cueTick) = (cueTick, contextTick);
        long end = legacy ? start + 40 + phase : End(contextTick, cueTick);
        var inputs = new List<(long Tick, int Port, byte Value)>();
        if (context >= 0) inputs.Add((contextTick, 6, (byte)context));
        if (cue >= 0) inputs.Add((cueTick, cue, 3));
        if (distractor) inputs.Add((start + 2, 7, 9));
        var before = clone.GetStatistics(); int offset = clone.ReadAudit().Count;
        var preimage = clone.CaptureProtocolSnapshot();
        Experiment008CNetwork.Advance(clone, end, inputs.OrderBy(x => x.Tick).ToArray());
        var audit = clone.ReadAudit().Skip(offset).ToArray();
        long[] outputs = audit.Where(a => a.Operation == "activation" && a.Actor == 5 && a.Success).Select(a => a.Tick).ToArray();
        string response = Classify(outputs, cueTick, cueTick + outcomeGap, cue >= 0);
        if (clone.GetStatistics().Faults != before.Faults) throw new InvalidOperationException("Probe fault.");
        foreach (int owner in new[] { 3, 4 })
            if (clone.ReadProgram(owner).Length > 1 && (clone.ReadMemory(owner)[1] != 0 || clone.ReadMemory(owner)[2] != 0)) throw new InvalidOperationException("Incomplete expiration.");
        var result = new { label, context, cue, phase, gap, outcomeGap, contextTick, cueTick, end, outputs, response };
        trace.Write(new { category, result, inputs = inputs.Select(e => new { e.Tick, e.Port, e.Value }), before = preimage, after = clone.CaptureProtocolSnapshot(), local = clone.ReadLocalPlasticityState(), audit });
        work.Add(category, before, clone.GetStatistics(), audit.Length);
        return result;
    }
}
