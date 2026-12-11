// Reruns the frozen ANAM-L2L-01 confirmation panel and prints the three-arm comparison.
// The study program (research/learning-to-learn-v1/src/Anam.L2L) is not modified: this
// demo launches it exactly as the original campaign did and only reads its output.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;

string? keep = null;
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--keep" && i + 1 < args.Length) keep = Path.GetFullPath(args[++i]);
    else
    {
        Console.Error.WriteLine("Usage: dotnet run --project demo/Anam.L2L.Demo -c Release [-- --keep OUTPUT_DIR]");
        return 2;
    }
}

string root = FindRepositoryRoot();
string study = Path.Combine(root, "research", "learning-to-learn-v1");
string plan = Path.Combine(study, "plans", "confirmation-v1.json");
string archived = Path.Combine(study, "runs", "confirmation-main", "histories.jsonl");
string engine = Path.Combine(AppContext.BaseDirectory, "Anam.L2L.dll");
string output = keep ?? Path.Combine(Path.GetTempPath(), "anam-l2l-demo-" + Guid.NewGuid().ToString("N"));

Console.WriteLine("ANAM learning-to-learn: rerunning the frozen confirmation panel");
Console.WriteLine("96 histories x 4 source tasks, then 4 new target tasks per arm (3,072 predictions per arm).");
Console.WriteLine();

var clock = Stopwatch.StartNew();
using (var process = Process.Start(new ProcessStartInfo("dotnet")
       {
           ArgumentList = { engine, "run", plan, output },
           RedirectStandardOutput = true,
           RedirectStandardError = true
       }) ?? throw new InvalidOperationException("Could not start the study program."))
{
    string stderr = process.StandardError.ReadToEnd();
    process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    if (process.ExitCode != 0)
    {
        Console.Error.WriteLine(stderr);
        return 1;
    }
}
clock.Stop();

string histories = Path.Combine(output, "histories.jsonl");
var arms = new Dictionary<string, (int Errors, int N, int First, int Second)>();
foreach (string line in File.ReadLines(histories))
{
    using var row = JsonDocument.Parse(line);
    foreach (var branch in row.RootElement.GetProperty("branches").EnumerateArray())
    {
        string id = branch.GetProperty("id").GetString()!;
        var positions = branch.GetProperty("positionErrors");
        var a = arms.GetValueOrDefault(id);
        arms[id] = (a.Errors + branch.GetProperty("errors").GetInt32(),
                    a.N + branch.GetProperty("n").GetInt32(),
                    a.First + positions[0].GetInt32(),
                    a.Second + positions[1].GetInt32());
    }
}

var labels = new (string Id, string Label)[]
{
    ("A", "Experienced learner (keeps its learned byte)"),
    ("B", "Same learner, learned byte reset"),
    ("C", "Strongest fixed rule from development")
};
Console.WriteLine($"{"Arm",-48}{"Errors",8}{"Predictions",13}{"1st try",9}{"2nd try",9}");
Console.WriteLine(new string('-', 87));
foreach (var (id, label) in labels)
{
    var a = arms[id];
    Console.WriteLine($"{id + "  " + label,-48}{a.Errors,8}{a.N,13}{a.First,9}{a.Second,9}");
}
Console.WriteLine();
Console.WriteLine("All arms see identical cues. On the first try nothing about the new task is known,");
Console.WriteLine("so all three make the same predictions. After one observed answer the experienced");
Console.WriteLine("learner already uses the feature preference it acquired on earlier tasks.");
Console.WriteLine();

string fresh = Sha256(histories);
bool identical = File.Exists(archived) && fresh == Sha256(archived);
Console.WriteLine($"Run time: {clock.Elapsed.TotalSeconds.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)} s");
Console.WriteLine($"histories.jsonl SHA-256: {fresh}");
Console.WriteLine(identical
    ? "Bit-identical to the archived confirmation run (runs/confirmation-main)."
    : "WARNING: output differs from the archived confirmation run.");

if (keep is null) Directory.Delete(output, recursive: true);
else Console.WriteLine($"Evidence kept in {output}");
return identical ? 0 : 1;

static string Sha256(string path)
{
    using var file = File.OpenRead(path);
    return Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant();
}

static string FindRepositoryRoot()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "Anam.sln"))) return dir.FullName;
    for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "Anam.sln"))) return dir.FullName;
    throw new DirectoryNotFoundException("Run the demo from inside the Anam repository.");
}
