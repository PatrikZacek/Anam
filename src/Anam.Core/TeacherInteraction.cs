namespace Anam.Core;
/// <summary>Attributable request, exact response, CLI evidence, and validation outcome.</summary>
public sealed record TeacherInteraction(string Id, string Phase, string Provider, DateTimeOffset StartedUtc,
    string Request, string Response, string Events, string Diagnostics, bool Accepted, string Outcome);
