using MeetingAgent.Application.Calendar;

namespace MeetingAgent.Tests.Calendar.Fakes;

public sealed class FakeCalendarProvider : ICalendarProvider
{
    private readonly IReadOnlyDictionary<string, IReadOnlyList<CalendarEvent>> _eventsByCalendar;

    public FakeCalendarProvider(IReadOnlyDictionary<string, IReadOnlyList<CalendarEvent>> eventsByCalendar)
    {
        _eventsByCalendar = eventsByCalendar;
    }

    public Task<IReadOnlyList<CalendarEvent>> GetEventsAsync(
        string calendarId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default)
    {
        var events = _eventsByCalendar.TryGetValue(calendarId, out var found)
            ? found
            : Array.Empty<CalendarEvent>();

        return Task.FromResult(events);
    }
}
