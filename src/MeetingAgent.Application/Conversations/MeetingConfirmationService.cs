using MeetingAgent.Application.Calendar;
using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Implementa a confirmação após sucesso no Google Calendar (RF64): executa o RSVP (accepted)
/// e só então confirma a reunião (RF65/RF66). Sem Calendar configurado, confirma localmente (RG-STATUS.2).
/// </summary>
public sealed class MeetingConfirmationService : IMeetingConfirmationService
{
    private readonly ICalendarProvider _calendarProvider;
    private readonly IImplanterDirectory _implanterDirectory;

    public MeetingConfirmationService(
        ICalendarProvider calendarProvider,
        IImplanterDirectory implanterDirectory)
    {
        _calendarProvider = calendarProvider;
        _implanterDirectory = implanterDirectory;
    }

    public async Task<ConfirmationOutcome> TryConfirmAsync(
        Meeting meeting,
        CancellationToken cancellationToken = default)
    {
        // Sem evento vinculado: não há o que gravar no Calendar — confirma localmente (RG-STATUS.2).
        if (string.IsNullOrWhiteSpace(meeting.ExternalCalendarEventId))
            return LocalConfirm(meeting);

        var calendarId = await ResolveCalendarIdAsync(meeting, cancellationToken);

        // Sem Calendar configurado (implantador sem agenda): sucesso determinístico (RNF07/RG-STATUS.2).
        if (calendarId is null)
            return LocalConfirm(meeting);

        // RF64: executa o RSVP; o email do participante é o calendarId do implantador.
        var accepted = await _calendarProvider.AcceptEventAsync(
            calendarId,
            meeting.ExternalCalendarEventId!,
            calendarId,
            cancellationToken);

        // RF65: falha → não confirma; retorna CalendarFailed para o chamador registrar e notificar.
        if (!accepted)
            return new ConfirmationOutcome(ConfirmationOutcomeKind.CalendarFailed);

        return LocalConfirm(meeting);
    }

    private static ConfirmationOutcome LocalConfirm(Meeting meeting)
    {
        meeting.Confirm();
        return new ConfirmationOutcome(ConfirmationOutcomeKind.Confirmed);
    }

    private async Task<string?> ResolveCalendarIdAsync(Meeting meeting, CancellationToken cancellationToken)
    {
        var implanter = await _implanterDirectory.GetImplanterAsync(meeting.ImplanterUserId, cancellationToken);
        return string.IsNullOrWhiteSpace(implanter?.CalendarId) ? null : implanter!.CalendarId;
    }
}
