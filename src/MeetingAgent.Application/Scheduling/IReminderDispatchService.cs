namespace MeetingAgent.Application.Scheduling;

public interface IReminderDispatchService
{
    Task<int> DispatchDueRemindersAsync(CancellationToken cancellationToken = default);
}
