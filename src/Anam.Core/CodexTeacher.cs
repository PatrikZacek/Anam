using System.Diagnostics;
using System.Text;
using System.Text.Json;
namespace Anam.Core;

/// <summary>One-shot ChatGPT-authenticated Codex teacher; never falls back to an API key or local model.</summary>
public sealed class CodexTeacher
{
    private bool _frozen;
    private bool _used;
    private readonly List<TeacherInteraction> _interactions = [];
    /// <summary>Copies the interaction ledger.</summary>
    public IReadOnlyList<TeacherInteraction> Interactions => _interactions.ToArray();
    /// <summary>True after irreversible teacher shutdown.</summary>
    public bool IsFrozen => _frozen;
    /// <summary>Permanently prohibits subsequent teacher calls.</summary>
    public void Freeze() => _frozen = true;

    /// <summary>Obtains one schema-constrained lesson before any sealed tasks exist.</summary>
    public async Task<TeacherLesson> TeachAsync(CancellationToken cancellationToken = default, string? curriculum = null)
    {
        if (_frozen || _used) throw new InvalidOperationException("Teacher is frozen or its one-interaction budget is exhausted.");
        _used = true;
        var prompt = curriculum ?? Prompt;
        var started = DateTimeOffset.UtcNow; var id = Guid.NewGuid().ToString("N");
        var directory = Path.Combine(Path.GetTempPath(), "AnamTeacher-" + id);
        Directory.CreateDirectory(directory);
        var response = ""; var events = ""; var diagnostics = "";
        try
        {
            var version = await RunAsync(["--version"], directory, null, 20, cancellationToken);
            diagnostics = version.Output + version.Error;
            var auth = await RunAsync(["login", "status"], directory, null, 20, cancellationToken);
            diagnostics += auth.Error + auth.Output;
            if (auth.ExitCode != 0 || !diagnostics.Contains("Logged in using ChatGPT", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Codex subscription authentication unavailable: " + diagnostics);
            var help = await RunAsync(["exec", "--help"], directory, null, 20, cancellationToken);
            if (help.ExitCode != 0 || !help.Output.Contains("--output-schema") || !help.Output.Contains("--ignore-user-config"))
                throw new InvalidOperationException("Installed Codex lacks required structured non-interactive flags.");
            var schema = Path.Combine(directory, "lesson.schema.json");
            var output = Path.Combine(directory, "lesson.json");
            await File.WriteAllTextAsync(schema, Schema, cancellationToken);
            var run = await RunAsync(["exec","--ignore-user-config","--ephemeral","--skip-git-repo-check",
                "--sandbox","read-only","--json","--color","never",
                "-c","forced_login_method=\"chatgpt\"","-c","model_provider=\"openai\"",
                "-c","features.shell_tool=false","-c","web_search=\"disabled\"",
                "--output-schema",schema,"--output-last-message",output,"-"], directory, prompt, 120, cancellationToken);
            events = run.Output; diagnostics += run.Error;
            if (run.ExitCode != 0) throw new InvalidOperationException($"Codex exec failed ({run.ExitCode}): {run.Error}");
            foreach (var line in events.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                using var doc = JsonDocument.Parse(line);
                if (doc.RootElement.TryGetProperty("item", out var item) && item.TryGetProperty("type", out var type) &&
                    type.GetString() is "command_execution" or "mcp_tool_call" or "web_search" or "file_change")
                    throw new InvalidOperationException("Teacher attempted a tool operation; lesson rejected.");
            }
            if (!File.Exists(output) || new FileInfo(output).Length > 160000) throw new FormatException("Missing or oversized teacher response.");
            response = await File.ReadAllTextAsync(output, cancellationToken);
            var lesson = TeacherLessonValidator.Parse(response);
            _interactions.Add(new(id, "A", "codex exec / ChatGPT subscription", started, prompt, response, events, diagnostics, true, "Validated ISA; functional success not assumed"));
            return lesson;
        }
        catch (Exception ex)
        {
            _interactions.Add(new(id, "A", "codex exec / ChatGPT subscription", started, prompt, response, events, diagnostics, false, ex.Message));
            throw;
        }
        finally { Freeze(); }
    }

    private static async Task<(int ExitCode, string Output, string Error)> RunAsync(string[] arguments, string directory, string? input, int timeoutSeconds, CancellationToken token)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
        var start = new ProcessStartInfo("codex")
        {
            WorkingDirectory = directory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var arg in arguments) start.ArgumentList.Add(arg);
        foreach (var key in new[] { "OPENAI_API_KEY", "CODEX_API_KEY", "ANAM_LLM_API_KEY", "OPENAI_BASE_URL", "CODEX_ACCESS_TOKEN" }) start.Environment.Remove(key);
        using var process = new Process { StartInfo = start };
        process.Start();
        try { process.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
        using var registration = deadline.Token.Register(() => { try { if (!process.HasExited) process.Kill(true); } catch (InvalidOperationException) { } });
        async Task<string> ReadBounded(StreamReader reader)
        {
            var text = new StringBuilder(); var buffer = new char[4096]; int read;
            while ((read = await reader.ReadAsync(buffer.AsMemory(), deadline.Token)) > 0)
            {
                if (text.Length + read > 1_000_000) { deadline.Cancel(); throw new InvalidOperationException("Teacher output budget exceeded."); }
                text.Append(buffer, 0, read);
            }
            return text.ToString();
        }
        var stdout = ReadBounded(process.StandardOutput); var stderr = ReadBounded(process.StandardError);
        try
        {
            if (input != null) await process.StandardInput.WriteAsync(input.AsMemory(), deadline.Token);
            process.StandardInput.Close();
            while (!process.HasExited)
            {
                deadline.Token.ThrowIfCancellationRequested(); process.Refresh();
                if (process.WorkingSet64 > 1_073_741_824 || process.TotalProcessorTime.TotalSeconds > 30)
                    throw new InvalidOperationException("Teacher process CPU/memory budget exceeded.");
                await Task.Delay(100, deadline.Token);
            }
            await process.WaitForExitAsync(CancellationToken.None);
            deadline.Token.ThrowIfCancellationRequested();
            return (process.ExitCode, await stdout, await stderr);
        }
        finally
        {
            if (!process.HasExited) process.Kill(true);
            await process.WaitForExitAsync(CancellationToken.None);
            try { await Task.WhenAll(stdout, stderr); } catch (OperationCanceledException) { } catch (InvalidOperationException) { }
        }
    }

    private const string Schema = """
    {"type":"object","additionalProperties":false,"required":["protocol","demonstrations","strategy"],"properties":{
      "protocol":{"type":"string","enum":["anam-teacher-v1"]},"strategy":{"type":"string"},
      "demonstrations":{"type":"array","items":{"type":"object","additionalProperties":false,
        "required":["family","assembly","explanation"],"properties":{"family":{"type":"string","enum":["arithmetic","decision"]},
        "assembly":{"type":"string"},"explanation":{"type":"string"}}}}}}
    """;

    /// <summary>Public teaching curriculum; contains no sealed instance, seed, or expected sealed output.</summary>
    public const string Prompt = """
    You are a teacher for a bounded virtual-neuron research experiment. Return only the requested JSON.
    Use no tools, files, network searches, agents, or shell. Everything needed is in this message.
    Produce exactly two runnable Anam ISA programs (one per family) and explanatory text.
    Each is a reusable neuron-local learning routine, NOT a single fixed solution.
    Family arithmetic: output (input + unknown k) modulo 256. Family decision: output 1 if input > unknown k, else 0.
    Public initial demonstration: k=0 for both. Related development k=1. Possible k range 0..7.
    No sealed tasks exist yet; you will be disconnected before they are generated. Do not request them.
    Local learning may use finite parameter search, but do not call it meta-learning. Explain how local search and reuse work.
    Environment sends KIND=0 data events; on each, write output to RAM[0]. Every data activation starts at byte 0 with eight zeroed byte registers.
    RAM persists across events. After a batch of inputs, KIND=1 carries READ value 1 if ALL outputs were correct, else 0.
    On a successful batch preserve your current program. On failure choose your own next candidate. No expected answers are sent.
    Need convergence within 16 feedback episodes, including when a previously successful routine is moved to another task.
    Input is unsigned byte. Arithmetic wraps modulo 256. <=512 code bytes, RAM[0..255], <=256 instructions per event.
    Assembly supports comments beginning semicolon, labels on their own line or before an instruction; decimal byte literals only.
    ISA: READ Rn; KIND Rn; CONST Rn byte; MOV Rd Rs; ADD Rd Rs; SUB Rd Rs; GT Rd Ra Rb (unsigned >);
    JZ Rn label; JMP label; LDR Rn address; STR address Rn; HALT; YIELD; NOP.
    PEEK Rn label reads the immediate byte of labeled CONST (numeric address also allowed).
    POKE label Rn changes only that CONST immediate; a local operation, not a host algorithm.
    Generalized code update: BEGIN clones current program to candidate; PATCH address Rn changes a candidate byte.
    PATCH label targets the OPCODE at label (unlike PEEK/POKE, which target CONST value label+2).
    COMMIT Rn validates all candidate code and atomically replaces active code for NEXT event; it ends this event even on failure.
    ABORT discards candidate. SAVE saves current code; RESTORE Rn restores saved code and ends activation.
    Optional STAGE Rn copies RAM prefix of length Rn (1..255) into candidate; TRIAL Rin Rout Rstatus runs candidate in zeroed scratch RAM,
    sharing the instruction budget, with no editing/real communication; output is scratch RAM[0], status indicates execution validity only.
    RECRUIT Rn installs valid candidate in a blank local neuron (result byte ID or 255); LINK Rtarget Rstrength (0 deletes,255 unit);
    SEND Rn sends through links, but this pilot scores your neuron's RAM[0], so use no recruitment unless essential.
    Use valid exact ISA only; no host code, multiplication, bitwise operations, or imagined instructions.
    Include one arithmetic and one decision demonstration, each starting with k=0 and able to adapt by its own executed instructions.
    Explanations are logged for humans; the VM receives only the compiled assembly. Strategy text cannot itself teach the VM.
    """;
}
