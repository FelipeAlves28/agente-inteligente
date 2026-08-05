namespace MeetingAgent.Application.Calendar;

public sealed record CalendarEvent(
    string ExternalEventId,
    string Title,
    string? Description,
    DateTime StartUtc,
    string? MeetingLink,
    IReadOnlyList<CalendarAttendee> Attendees,
    string? OrganizerEmail,
    DateTime? EndUtc = null);
