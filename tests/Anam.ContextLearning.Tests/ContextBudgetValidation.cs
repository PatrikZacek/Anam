using System.Text.Json;
using Anam.Experiments;

namespace Anam.ContextLearning.Tests;

/// <summary>Engineering feasibility of a retained six-stage case, charging live and detached probe work.</summary>
public static class ContextBudgetValidation
{
    /// <summary>Runs a target-independent workload once; any exceeded original budget blocks C2.</summary>
    public static int Run(string output)
    {
        if (Directory.Exists(output)) throw new IOException("Fresh output required.");
        Directory.CreateDirectory(output);
        var m = Experiment008CNetwork.Create(); var work = new Experiment008BWork();
        string status = "PASS", stage = "initial", operation = "initial"; string? error = null;
        int completed = 0, probes = 0;
        using var progress = new StreamWriter(new FileStream(Path.Combine(output, "progress.jsonl"), FileMode.CreateNew));
        try
        {
            // Eight opportunities in each of A/B/C/E/F: two balanced passes of four slots for interleaving.
            // Uniform outcome presence/absence alternates by pass, not the C2 crossed target family.
            foreach (string block in new[] { "A", "B", "C", "E", "F" })
            {
                stage = block;
                for (int i = 0; i < 8; i++)
                {
                    operation = "training";
                    var before = m.GetStatistics(); int count = m.ReadAudit().Count;
                    int context = block == "A" ? 1 : block is "B" or "E" or "F" ? 2 : 1 + i / 2 % 2;
                    Experiment008CNetwork.Episode(m, context, i % 2, (i / 4) % 2 == 0);
                    work.Add(before, m.GetStatistics(), m.ReadAudit().Count - count + 1); completed++;
                    operation = "trajectory-probe";
                    foreach (int c in new[] { 1, 2 }) foreach (int cue in new[] { 0, 1 })
                    {
                        var response = Experiment008CNetwork.Probe(m, c, cue, work: work); probes++;
                        progress.WriteLine(JsonSerializer.Serialize(new { stage, opportunity = i + 1, c, cue, response, work.Deliveries, work.Instructions, work.AuditRecords }));
                    }
                }
                if (block == "C")
                {
                    stage = "D"; operation = "retention";
                    var before = m.GetStatistics(); int count = m.ReadAudit().Count;
                    Experiment008CNetwork.Advance(m, m.CurrentTick + 32);
                    work.Add(before, m.GetStatistics(), m.ReadAudit().Count - count + 1);
                }
            }
            stage = "F-endpoint"; operation = "endpoint-probe";
            foreach (int c in new[] { 1, 2 }) foreach (int cue in new[] { 0, 1 })
            {
                var response = Experiment008CNetwork.Probe(m, c, cue, work: work); probes++;
                progress.WriteLine(JsonSerializer.Serialize(new { stage, c, cue, response, work.Deliveries, work.Instructions, work.AuditRecords }));
            }
        }
        catch (Exception e) { status = "C1_RESOURCE_FEASIBILITY_FAIL"; error = e.ToString(); }
        using var file = new FileStream(Path.Combine(output, "results.json"), FileMode.CreateNew);
        JsonSerializer.Serialize(file, new { version = "008C-C1-v1", status, stage, operation, completedOpportunities = completed, completedProbes = probes,
            plannedOpportunities = 40, plannedTrajectoryProbes = 160, plannedFinalEndpointProbes = 4, note = "Lower-bound workload: other endpoints, robustness and causal probes not yet charged; no scientific seeds or targets.",
            work.Deliveries, work.Instructions, work.AuditRecords, limits = new { deliveries = 8192, instructions = 2000000, auditRecords = 100000 }, error });
        Console.WriteLine(status);
        return status == "PASS" ? 0 : 1;
    }
}
