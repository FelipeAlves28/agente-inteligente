using MeetingAgent.Application.Calendar;

namespace MeetingAgent.Tests.Scheduling.Fakes;

public sealed class FakeCalendarSyncService : ICalendarSyncService
{
    public int Calls { get; private set; }

    public Task<CalendarSyncResult> SyncNextBusinessDayAsync(CancellationToken cancellationToken = default)
    {
        Calls++;
        return Task.FromResult(new CalendarSyncResult(0, 0, 0));
    }
}
