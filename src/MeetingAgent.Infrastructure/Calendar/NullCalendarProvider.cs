using MeetingAgent.Application.Calendar;
using Microsoft.Extensions.Logging;

namespace MeetingAgent.Infrastructure.Calendar;

/// <summary>
/// Fallback usado quando o Google Calendar não está configurado.
/// Mantém o fluxo funcionando (RNF07) retornando uma agenda vazia.
/// </summary>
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
        // Sem Calendar configurado: confirma localmente (RG-STATUS.2/RNF07).
        return Task.FromResult(true);
    }
}
