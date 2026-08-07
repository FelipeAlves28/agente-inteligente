namespace MeetingAgent.Application.Calendar;

public interface ICalendarSyncService
{
    Task<CalendarSyncResult> SyncNextBusinessDayAsync(CancellationToken cancellationToken = default);
}
