namespace MeetingAgent.Application.AI;

public sealed record MessageGenerationContext(
    string? ContactName,
    string? CompanyName,
    string ImplanterName,
    DateTime ScheduledAtLocal,
    string? MeetingType = null,
    string? MeetingLink = null,
    string? RepresentativeName = null,
    string? Observations = null);
