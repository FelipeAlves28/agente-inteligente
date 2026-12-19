namespace MeetingAgent.Application.Scheduling;

public interface INoResponseDispatchService
{
    Task<int> DispatchNoResponsesAsync(CancellationToken cancellationToken = default);
}
