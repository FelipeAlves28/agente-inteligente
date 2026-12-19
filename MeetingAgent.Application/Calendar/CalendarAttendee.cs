namespace MeetingAgent.Application.Calendar;

public sealed record CalendarAttendee(
    string? Email,
    string? DisplayName,
    bool IsOrganizer);
