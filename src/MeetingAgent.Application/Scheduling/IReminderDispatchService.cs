namespace MeetingAgent.Application.Scheduling;

public interface IReminderDispatchService
{
    Task<int> DispatchDueRemindersAsync(CancellationToken cancellationToken = default);

    Task<ManualDispatchResult> DispatchReminderForMeetingAsync(int meetingId, CancellationToken cancellationToken = default);
}
