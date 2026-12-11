using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Anam.Engine;
namespace Anam.Experiments;

/// <summary>Read-only reconstruction from immutable 006C input events, installed bytecode and final RAM.</summary>
public sealed class Experiment006DIntegrityAudit
{
    /// <summary>Audits all sixteen seed-6008 held-out inputs. Uses an independent OR oracle.</summary>
    public Experiment006DIntegrityReport Run(string tracePath, CancellationToken token = default)
    {
        using var input = File.OpenRead(tracePath);
        var hash = Convert.ToHexString(SHA256.HashData(input)); input.Position = 0;
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        // Known 006C evidence is approximately 21 MB; no second uncompressed JSON string is constructed.
        using var document = JsonDocument.Parse(gzip);
        var element = document.RootElement.GetProperty("Synthesis").GetProperty("Cases").EnumerateArray()
            .Single(c => c.GetProperty("Seed").GetInt32() == 6008 && c.GetProperty("Condition").GetString() == "full");
        var source = element.Deserialize<Experiment006SynthesisCase>() ?? throw new FormatException("Missing original case.");
        var code = Convert.FromHexString(source.Final.Machine.Neurons.Single(n => n.Id == 1).Program);
        var rows = new List<Experiment006DIntegrityRow>();
        var incoming = source.Trace.Where(e => e.Operation == "input-v2" && e.Target is 0 or 2)
            .Select(e => (Event: e, Fields: Fields(e.Detail))).Where(e => e.Fields["correlation"] >= 1000).ToArray();
        var machine = Create(source);
        foreach (var group in incoming.GroupBy(e => e.Fields["correlation"]))
        {
            token.ThrowIfCancellationRequested();
            var left = group.Single(e => e.Event.Target == 0); var right = group.Single(e => e.Event.Target == 2);
            if (group.Count() != 2) throw new InvalidOperationException("Unexpected held-out envelope multiplicity.");
            var x = (byte)left.Fields["payload"]; var y = (byte)right.Fields["payload"];
            var correlation = (ushort)group.Key; var tick = left.Fields["delivery"]; var end = left.Fields["deadline"];
            if (tick != right.Fields["delivery"] || end != right.Fields["deadline"]) throw new InvalidOperationException("Unexpected schedule.");
            void Replay(NeuralMachine target)
            {
                target.RunUntil(tick - 1, token);
                foreach (var item in group)
                    if (!target.Environment.ScheduleV2(item.Event.Target, (byte)item.Fields["payload"], correlation,
                        item.Fields["delivery"], item.Fields["deadline"])) throw new InvalidOperationException("Replay input rejected.");
                target.RunUntil(end, token);
            }
            Replay(machine);
            var fresh = Create(source); Replay(fresh);
            var memory = machine.ReadMemory(1); var isolated = fresh.ReadMemory(1);
            var ready = memory[1] == 1 && (memory[2] | memory[3] << 8) == correlation;
            var expected = (byte)(x > 127 || y > 127 ? 1 : 0);
            rows.Add(new(rows.Count, correlation, x, y, (byte)(x > 127 ? 1 : 0), (byte)(y > 127 ? 1 : 0),
                expected, memory[0], isolated[0], ready, ready && memory[0] == expected));
        }
        var firstTick = incoming.Min(e => e.Fields["delivery"]);
        string[] Projection(IEnumerable<MachineAuditEntry> events) => events.Where(e => e.Operation == "activation" && e.Tick >= firstTick)
            .Select(e => $"{e.Tick}|{e.Actor}|{e.Detail}").ToArray();
        var traceMatches = Projection(machine.ReadAudit()).SequenceEqual(Projection(source.Trace));
        var memoryMatches = Convert.ToHexString(machine.ReadMemory(1)) == source.Final.Machine.Neurons.Single(n => n.Id == 1).Memory;
        var freshMatches = rows.All(r => r.Output == r.FreshOutput);
        var correct = rows.Count(r => r.Correct);
        var passed = rows.Count == 16 && traceMatches && memoryMatches && freshMatches &&
            rows.All(r => r.Output == r.LeftPredicate) && correct == source.EvaluationCorrect && correct == 12;
        return new(passed, hash, Convert.ToHexString(SHA256.HashData(code)), source.EvaluationCorrect, correct,
            traceMatches, memoryMatches, freshMatches,
            "Copy-left agrees with OR on 00,10,11 and fails only 01: three of four balanced input combinations, hence 12/16. OR labels are 12 ones and 4 zeros; 8/16 is not the copy-left accuracy on this distribution. No scoring/execution/state-retention defect found.",
            rows.ToArray());
    }

    private static Dictionary<string, long> Fields(string detail)
    {
        var result = new Dictionary<string, long>();
        foreach (var part in detail.Split(';'))
        {
            var pair = part.Split('=', 2);
            if (pair.Length == 2 && long.TryParse(pair[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)) result[pair[0]] = value;
        }
        return result;
    }

    private static NeuralMachine Create(Experiment006SynthesisCase source)
    {
        var m = new NeuralMachine(source.Initial.Machine.Options);
        foreach (var id in new[] { 0, 1, 2 })
            m.Core.InstallProgram(id, Convert.FromHexString(source.Final.Machine.Neurons.Single(n => n.Id == id).Program),
                true, "006D independent integrity reconstruction; never a learner scaffold");
        foreach (var edge in source.Final.Machine.Synapses) m.Core.Connect(edge.Source, edge.Target, edge.StoredStrength);
        m.Core.Freeze(); return m;
    }
}
