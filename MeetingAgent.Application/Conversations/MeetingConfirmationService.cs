using MeetingAgent.Application.Calendar;
using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Conversations;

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
        if (string.IsNullOrWhiteSpace(meeting.ExternalCalendarEventId))
            return LocalConfirm(meeting);

        var calendarId = await ResolveCalendarIdAsync(meeting, cancellationToken);

        if (calendarId is null)
            return LocalConfirm(meeting);

        var accepted = await _calendarProvider.AcceptEventAsync(
            calendarId,
            meeting.ExternalCalendarEventId!,
            calendarId,
            cancellationToken);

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
