using MeetingAgent.Application.Calendar;

namespace MeetingAgent.Tests.Calendar.Fakes;

public sealed class FakeCalendarProvider : ICalendarProvider
{
    private readonly IReadOnlyDictionary<string, IReadOnlyList<CalendarEvent>> _eventsByCalendar;
    private readonly IReadOnlySet<string> _failingCalendars;

    public FakeCalendarProvider(
        IReadOnlyDictionary<string, IReadOnlyList<CalendarEvent>> eventsByCalendar,
        IReadOnlySet<string>? failingCalendars = null)
    {
        _eventsByCalendar = eventsByCalendar;
        _failingCalendars = failingCalendars ?? new HashSet<string>();
    }

    public Task<IReadOnlyList<CalendarEvent>> GetEventsAsync(
        string calendarId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default)
    {
        if (_failingCalendars.Contains(calendarId))
            throw new InvalidOperationException($"Agenda inacessível: {calendarId}");

        var events = _eventsByCalendar.TryGetValue(calendarId, out var found)
            ? found
            : Array.Empty<CalendarEvent>();

        return Task.FromResult(events);
    }

    public Task<CalendarEvent?> GetEventAsync(
        string calendarId,
        string externalEventId,
        CancellationToken cancellationToken = default)
    {
        if (_failingCalendars.Contains(calendarId))
            throw new InvalidOperationException($"Agenda inacessível: {calendarId}");

        var calendarEvent = _eventsByCalendar.TryGetValue(calendarId, out var found)
            ? found.FirstOrDefault(candidate => candidate.ExternalEventId == externalEventId)
            : null;

        return Task.FromResult(calendarEvent);
    }
}
