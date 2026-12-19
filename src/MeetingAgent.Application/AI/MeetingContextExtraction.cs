namespace MeetingAgent.Application.AI;

public sealed record MeetingContextExtraction(
    string? ClientName = null,
    string? CompanyName = null,
    string? RepresentativeName = null,
    string? ImplanterName = null,
    string? Objective = null,
    string? MeetingLink = null,
    string? Phone = null,
    string? Observations = null,
    string? AdditionalNotes = null)
{
    public static MeetingContextExtraction Empty { get; } = new();
}
