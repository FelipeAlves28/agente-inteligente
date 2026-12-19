using MeetingAgent.Application.Calendar;
using Microsoft.Extensions.Logging;

namespace MeetingAgent.Infrastructure.Calendar;

public sealed class NullCalendarProvider : ICalendarProvider
{
    private readonly ILogger<NullCalendarProvider> _logger;

    public NullCalendarProvider(ILogger<NullCalendarProvider> logger)
    {
        _logger = logger;
    }

    public Task<IReadOnlyList<CalendarEvent>> GetEventsAsync(
        string calendarId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("Google Calendar não configurado. Sincronização ignorada para {CalendarId}.", calendarId);
        return Task.FromResult<IReadOnlyList<CalendarEvent>>(Array.Empty<CalendarEvent>());
    }

    public Task<CalendarEvent?> GetEventAsync(
        string calendarId,
        string externalEventId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("Google Calendar não configurado. Atualização ignorada para {CalendarId}.", calendarId);
        return Task.FromResult<CalendarEvent?>(null);
    }

    public Task<CalendarEvent?> UpdateEventScheduleAsync(
        string calendarId,
        string externalEventId,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("Google Calendar não configurado. Reagendamento não pôde ser gravado para {CalendarId}.", calendarId);
        return Task.FromResult<CalendarEvent?>(null);
    }

    public Task<bool> AcceptEventAsync(
        string calendarId,
        string externalEventId,
        string attendeeEmail,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(true);
    }
}
