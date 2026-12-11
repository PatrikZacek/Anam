using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Anam.L2L;

internal sealed record HistoryPlan(string Id, string Seed, int Axis, bool Mismatch);
internal sealed record BranchPlan(string Id, bool RetainRegulator);
internal sealed record ConfigPlan(string Id, string Mode, int Bound, BranchPlan[] Branches);
internal sealed class StudyPlan
{
    public required string Panel { get; init; }
    public required HistoryPlan[] Histories { get; init; }
    public required ConfigPlan[] Configurations { get; init; }
    public long InstructionCap { get; init; } = 2_000_000;
    public long DeliveryCap { get; init; } = 8192;
    public long TraceCap { get; init; } = 320_000;
    public long VmAuditCap { get; init; } = 160_000;

    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true
    };

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Panel) || Histories is not { Length: > 0 } ||
            Configurations is not { Length: > 0 } || InstructionCap < 1 || DeliveryCap < 1 ||
            VmAuditCap is < 1 or > 160_000 || TraceCap < 1)
            throw new InvalidDataException("Incomplete panel or invalid work ceilings.");
        RequireUnique(Histories.Select(h => h.Id), "history IDs");
        RequireUnique(Histories.Select(h => h.Seed), "history seeds");
        RequireUnique(Configurations.Select(c => c.Id), "configuration IDs");
        foreach (var h in Histories)
            if (h.Axis is not (0 or 1)) throw new InvalidDataException("Axis must be 0 or 1.");
        foreach (var c in Configurations)
            if (string.IsNullOrWhiteSpace(c.Mode) || c.Bound < 1 || c.Branches is not { Length: > 0 })
                throw new InvalidDataException("A configuration needs its bounded mode and branches.");
        RequireUnique(Configurations.SelectMany(c => c.Branches).Select(b => b.Id), "branch IDs");
    }

    private static void RequireUnique(IEnumerable<string> values, string description)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var value in values)
            if (string.IsNullOrWhiteSpace(value) || value.Contains('\0') || !seen.Add(value))
                throw new InvalidDataException("Empty, invalid or repeated " + description);
    }
}

internal sealed record Trial(int Cue, int Outcome, bool Flipped);
internal sealed record TaskSequence(string Phase, int Task, int Axis, int Polarity, Trial[] Trials);

internal sealed class EnvironmentSchedule
{
    public const int SourceTasks = 4;
    public const int TargetTasks = 4;
    public const int SourceEvents = 12;
    public const int TargetEvents = 8;
    public readonly TaskSequence[] Sources;
    public readonly TaskSequence[] Targets;

    public EnvironmentSchedule(HistoryPlan history)
    {
        Sources = Generate(history.Seed, "source", history.Axis, SourceTasks, SourceEvents);
        Targets = Generate(history.Seed, "target", history.Mismatch ? 1 - history.Axis : history.Axis,
            TargetTasks, TargetEvents);
    }

    private static TaskSequence[] Generate(string seed, string phase, int axis, int tasks, int events)
    {
        var result = new TaskSequence[tasks];
        for (int task = 0; task < tasks; task++)
        {
            string root = string.Join('\0', "ANAM-L2L-01/v1", seed, phase,
                task.ToString(CultureInfo.InvariantCulture));
            int polarity = Uniform(root + "\0polarity", 2);
            var trials = new Trial[events];
            for (int i = 0; i < events; i++)
            {
                string eventKey = root + "\0" + i.ToString(CultureInfo.InvariantCulture);
                int cue = Uniform(eventKey + "\0cue", 4);
                int feature = axis == 0 ? cue >> 1 : cue & 1;
                bool flipped = Uniform(eventKey + "\0noise", 20) == 0;
                trials[i] = new(cue, feature ^ polarity ^ (flipped ? 1 : 0), flipped);
            }
            result[task] = new(phase, task, axis, polarity, trials);
        }
        return result;
    }

    // Rejection avoids a modulo bias for the 1/20 independent label flip.
    private static int Uniform(string key, uint count)
    {
        ulong limit = (1ul << 32) / count * count;
        for (int draw = 0; ; draw++)
        {
            string domain = key + "\0" + draw.ToString(CultureInfo.InvariantCulture);
            uint word = BinaryPrimitives.ReadUInt32LittleEndian(SHA256.HashData(Encoding.UTF8.GetBytes(domain)));
            if (word < limit) return (int)(word % count);
        }
    }
}
