using MeetingAgent.Application.AI;
using MeetingAgent.Domain.Meetings;
using Microsoft.Extensions.Logging;

namespace MeetingAgent.Application.Calendar;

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
            _logger.LogWarning(
                exception,
                "Falha ao atualizar a reunião {MeetingId} pelo Calendar; usando os dados atuais.",
                meeting.Id);
            return false;
        }
    }
}
