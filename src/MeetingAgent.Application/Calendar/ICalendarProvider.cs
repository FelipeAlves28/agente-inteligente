namespace MeetingAgent.Application.Calendar;

public interface ICalendarProvider
{
    Task<IReadOnlyList<CalendarEvent>> GetEventsAsync(
        string calendarId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lê um evento específico da agenda (RF37). Retorna <c>null</c> quando o evento não existe
    /// mais ou o provedor não está disponível, sem interromper o fluxo (RNF07).
    /// </summary>
    Task<CalendarEvent?> GetEventAsync(
        string calendarId,
        string externalEventId,
        CancellationToken cancellationToken = default);
}
