using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Calendar;

public interface IMeetingCalendarRefresher
{
    Task<bool> RefreshAsync(Meeting meeting, CancellationToken cancellationToken = default);
}
