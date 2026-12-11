using System.Text.Json;
namespace Anam.Experiments;
/// <summary>Public reusable lesson acceptance curriculum; excludes seeds and sealed instances.</summary>
public static class Experiment005Curriculum
{
    /// <summary>Builds the bounded teacher request before any task generation.</summary>
    public static string Create() => """
        You are the bounded Codex teacher in ANAM Experiment 005. Use no tools, shell, agents, files or network.
        This is an acceptance/transcription session, not a request to claim independent invention.
        Return the supplied lesson as JSON under the required schema, preserving both Assembly strings EXACTLY.
        You may clarify explanatory text but must not modify the code or introduce task-specific answers.
        This scaffold was preauthored by the development Codex session; that origin will remain recorded.
        Protocol-v1 compatibility labels arithmetic and decision mean source neuron 0 and source neuron 2 here.
        Sensors receive independent unsigned byte inputs; each computes a decision, emits 1 or 2 to avoid zero-spike loss,
        and executes local enumeration only after one-bit failed-batch feedback. Source 0 builds a two-event accumulator
        in RAM and uses STAGE, TRIAL, RECRUIT and LINK after failure; source 2 links locally.
        This demonstrates safe construction from a reusable template; it is NOT discovery of a new learning algorithm.
        No sealed tasks exist yet. The accepted lesson will be hashed, saved, frozen and replayed without model calls.
        The environment will evaluate a finite composition grammar and a separate representable out-of-grammar family.
        1000 CPU-only neurons, 512 code bytes, 256 RAM bytes, 256 instructions/event. No host learner repairs.
        Lesson to return:
        """ + JsonSerializer.Serialize(new Experiment005Scaffold().Lesson);
}