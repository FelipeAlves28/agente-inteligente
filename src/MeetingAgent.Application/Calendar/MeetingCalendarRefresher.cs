using MeetingAgent.Application.AI;
using MeetingAgent.Domain.Meetings;
using Microsoft.Extensions.Logging;

namespace MeetingAgent.Application.Calendar;

/// <summary>
/// Implementação do RF37: relê o evento específico da agenda e atualiza a reunião. Se a
/// reunião não tem evento vinculado, o implantador não é encontrado, o evento sumiu ou o
/// Calendar falha/está indisponível, mantém os dados atuais sem interromper o fluxo (RNF07).
/// </summary>
public sealed class MeetingCalendarRefresher : IMeetingCalendarRefresher
{
    private readonly IImplanterDirectory _implanterDirectory;
    private readonly ICalendarProvider _calendarProvider;
    private readonly IMeetingContextExtractor _contextExtractor;
    private readonly ILogger<MeetingCalendarRefresher> _logger;

    public MeetingCalendarRefresher(
        IImplanterDirectory implanterDirectory,
        ICalendarProvider calendarProvider,
        IMeetingContextExtractor contextExtractor,
        ILogger<MeetingCalendarRefresher> logger)
    {
        _implanterDirectory = implanterDirectory;
        _calendarProvider = calendarProvider;
        _contextExtractor = contextExtractor;
        _logger = logger;
    }

    public async Task<bool> RefreshAsync(Meeting meeting, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(meeting.ExternalCalendarEventId))
            return false;

        try
        {
            var implanter = await _implanterDirectory.GetImplanterAsync(meeting.ImplanterUserId, cancellationToken);
            if (implanter is null || string.IsNullOrWhiteSpace(implanter.CalendarId))
                return false;

            var calendarEvent = await _calendarProvider.GetEventAsync(
                implanter.CalendarId,
                meeting.ExternalCalendarEventId,
                cancellationToken);

            if (calendarEvent is null)
                return false;

            var extraction = await _contextExtractor.ExtractAsync(calendarEvent.Description, cancellationToken);
            var context = CalendarContextMapper.BuildContext(extraction, calendarEvent.EndUtc);
            var meetingLink = calendarEvent.MeetingLink ?? extraction.MeetingLink;

            meeting.UpdateFromCalendar(
                calendarEvent.Title,
                calendarEvent.StartUtc,
                meetingLink,
                extraction.Objective,
                calendarEvent.Description,
                context);

            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // RNF07: falha ao reler o Calendar não impede o envio com os dados atuais.
            _logger.LogWarning(
                exception,
                "Falha ao atualizar a reunião {MeetingId} pelo Calendar; usando os dados atuais.",
                meeting.Id);
            return false;
        }
    }
}
