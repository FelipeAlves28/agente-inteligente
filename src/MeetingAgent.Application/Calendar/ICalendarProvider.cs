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

    /// <summary>
    /// Atualiza o início/fim de um evento existente, preservando os demais campos (RF43).
    /// Retorna o evento atualizado, ou <c>null</c> quando o provedor não está disponível ou a
    /// atualização falha — nesse caso o reagendamento não é confirmado ao cliente (RF47/RNF07).
    /// </summary>
    Task<CalendarEvent?> UpdateEventScheduleAsync(
        string calendarId,
        string externalEventId,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Marca a presença do participante como aceita no evento (RSVP — RF64).
    /// Retorna <c>true</c> em sucesso; <c>false</c> quando o provedor não está disponível ou
    /// a operação falha — nesse caso a confirmação não é registrada (RF65/RNF07).
    /// </summary>
    Task<bool> AcceptEventAsync(
        string calendarId,
        string externalEventId,
        string attendeeEmail,
        CancellationToken cancellationToken = default);
}
