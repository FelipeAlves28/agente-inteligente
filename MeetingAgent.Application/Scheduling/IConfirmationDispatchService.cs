namespace MeetingAgent.Application.Scheduling;

public interface IConfirmationDispatchService
{
    Task<int> DispatchForNextBusinessDayAsync(CancellationToken cancellationToken = default);

    Task<ManualDispatchResult> DispatchForMeetingAsync(int meetingId, CancellationToken cancellationToken = default);
}
