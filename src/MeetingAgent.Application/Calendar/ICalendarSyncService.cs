namespace MeetingAgent.Application.Calendar;

public interface ICalendarSyncService
{
    Task<CalendarSyncResult> SyncTomorrowAsync(CancellationToken cancellationToken = default);
}
