namespace MeetingAgent.Application.Scheduling;

public interface IConfirmationDispatchService
{
    Task<int> DispatchForNextBusinessDayAsync(CancellationToken cancellationToken = default);

    /// <summary>Envia imediatamente a confirmação de uma reunião específica (RF33/RF34).</summary>
    Task<ManualDispatchResult> DispatchForMeetingAsync(int meetingId, CancellationToken cancellationToken = default);
}
