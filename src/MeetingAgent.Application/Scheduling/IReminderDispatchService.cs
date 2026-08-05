namespace MeetingAgent.Application.Scheduling;

public interface IReminderDispatchService
{
    Task<int> DispatchDueRemindersAsync(CancellationToken cancellationToken = default);

    /// <summary>Envia imediatamente o lembrete de uma reunião específica (RF33/RF34).</summary>
    Task<ManualDispatchResult> DispatchReminderForMeetingAsync(int meetingId, CancellationToken cancellationToken = default);
}
