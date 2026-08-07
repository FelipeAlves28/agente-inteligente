using MeetingAgent.Application.Calendar;

namespace MeetingAgent.Tests.Calendar.Fakes;

public sealed class FakeCalendarProvider : ICalendarProvider
{
    private readonly IReadOnlyDictionary<string, IReadOnlyList<CalendarEvent>> _eventsByCalendar;
    private readonly IReadOnlySet<string> _failingCalendars;
    private readonly IReadOnlySet<string> _updateReturnsNull;
    private readonly IReadOnlySet<string> _acceptReturnsFalse;

    public FakeCalendarProvider(
        IReadOnlyDictionary<string, IReadOnlyList<CalendarEvent>> eventsByCalendar,
        IReadOnlySet<string>? failingCalendars = null,
        IReadOnlySet<string>? updateReturnsNull = null,
        IReadOnlySet<string>? acceptReturnsFalse = null)
    {
        _eventsByCalendar = eventsByCalendar;
        _failingCalendars = failingCalendars ?? new HashSet<string>();
        _updateReturnsNull = updateReturnsNull ?? new HashSet<string>();
        _acceptReturnsFalse = acceptReturnsFalse ?? new HashSet<string>();
    }

    /// <summary>Última chamada de atualização recebida, para asserção nos testes de reagendamento.</summary>
    public (string CalendarId, string EventId, DateTimeOffset StartUtc, DateTimeOffset EndUtc)? LastUpdate { get; private set; }

    /// <summary>Última chamada de confirmação (RSVP) recebida, para asserção nos testes.</summary>
    public (string CalendarId, string EventId, string AttendeeEmail)? LastAccept { get; private set; }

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

    public Task<CalendarEvent?> UpdateEventScheduleAsync(
        string calendarId,
        string externalEventId,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        CancellationToken cancellationToken = default)
    {
        LastUpdate = (calendarId, externalEventId, startUtc, endUtc);

        if (_updateReturnsNull.Contains(calendarId))
            return Task.FromResult<CalendarEvent?>(null);

        var existing = _eventsByCalendar.TryGetValue(calendarId, out var found)
            ? found.FirstOrDefault(candidate => candidate.ExternalEventId == externalEventId)
            : null;

        var updated = (existing ?? new CalendarEvent(externalEventId, "(evento)", null, startUtc.UtcDateTime, null, Array.Empty<CalendarAttendee>(), null))
            with
            {
                StartUtc = startUtc.UtcDateTime,
                EndUtc = endUtc.UtcDateTime
            };

        return Task.FromResult<CalendarEvent?>(updated);
    }

    public Task<bool> AcceptEventAsync(
        string calendarId,
        string externalEventId,
        string attendeeEmail,
        CancellationToken cancellationToken = default)
    {
        LastAccept = (calendarId, externalEventId, attendeeEmail);
        return Task.FromResult(!_acceptReturnsFalse.Contains(calendarId));
    }
}
