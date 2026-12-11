using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Anam.L2L;

internal sealed class EvidenceWriter(string directory) : IDisposable
{
    private readonly StreamWriter traces = Open(Path.Combine(directory, "traces.jsonl.gz"), true);
    private readonly StreamWriter summaries = Open(Path.Combine(directory, "histories.jsonl"), false);
    private readonly StreamWriter audit = Open(Path.Combine(directory, "vm-audit.jsonl.gz"), true);

    private static StreamWriter Open(string path, bool compress)
    {
        Stream stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        if (compress) stream = new GZipStream(stream, CompressionLevel.Fastest);
        return new StreamWriter(stream, new UTF8Encoding(false), 16_384) { NewLine = "\n" };
    }

    public void Trace(object row) => traces.WriteLine(JsonSerializer.Serialize(row, StudyPlan.Json));
    public void Audit(object row) => audit.WriteLine(JsonSerializer.Serialize(row, StudyPlan.Json));
    public void History(object row)
    {
        summaries.WriteLine(JsonSerializer.Serialize(row, StudyPlan.Json));
        summaries.Flush();
        audit.Flush();
        traces.Flush();
    }

    public void Dispose()
    {
        try { traces.Dispose(); }
        finally
        {
            try { audit.Dispose(); }
            finally { summaries.Dispose(); }
        }
    }
}

internal static class Program
{
    private static void WriteNew(string path, object value)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        JsonSerializer.Serialize(stream, value, StudyPlan.Json);
        stream.WriteByte((byte)'\n');
    }

    private static string Digest(string path)
    {
        using var file = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant();
    }

    private static void Run(string planPath, string output)
    {
        byte[] document = File.ReadAllBytes(planPath);
        var plan = JsonSerializer.Deserialize<StudyPlan>(document, StudyPlan.Json) ??
            throw new InvalidDataException("Missing study plan.");
        plan.Validate();
        Directory.CreateDirectory(output);
        if (Directory.EnumerateFileSystemEntries(output).Any())
            throw new IOException("A run requires a new or empty output directory.");
        string planSha256 = Convert.ToHexString(SHA256.HashData(document)).ToLowerInvariant();
        WriteNew(Path.Combine(output, "started.json"), new { version = 1, plan.Panel, planSha256 });
        using (var evidence = new EvidenceWriter(output))
        {
            foreach (var history in plan.Histories)
                evidence.History(new HistoryRunner(plan, history, evidence).Run());
        }
        string[] names = ["started.json", "traces.jsonl.gz", "vm-audit.jsonl.gz", "histories.jsonl"];
        var artifacts = names.Select(name =>
        {
            string path = Path.Combine(output, name);
            return new { name, sha256 = Digest(path), bytes = new FileInfo(path).Length };
        }).ToArray();
        WriteNew(Path.Combine(output, "manifest.json"), new { version = 1, plan.Panel, planSha256,
            histories = plan.Histories.Length, configurations = plan.Configurations.Length,
            branches = plan.Configurations.Sum(c => c.Branches.Length), artifacts });
        Console.WriteLine($"Completed {plan.Histories.Length} histories and closed all evidence streams.");
    }

    public static int Main(string[] args)
    {
        try
        {
            if (args is ["run", var plan, var output])
                Run(plan, output);
            else if (args is ["mechanics", var target])
                WriteNew(target, FeatureMechanics.Verify());
            else
                throw new ArgumentException("Use run PLAN.json OUTPUT_DIR or mechanics OUTPUT.json.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }
}
