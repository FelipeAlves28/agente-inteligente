namespace MeetingAgent.Application.AI;

public sealed record MeetingQuestionContext(
    string Question,
    string? ClientName,
    string? CompanyName,
    string? RepresentativeName,
    string ImplanterName,
    DateTime ScheduledAtLocal,
    DateTime? EndLocal,
    string? Objective,
    string? MeetingLink,
    string? Observations);
