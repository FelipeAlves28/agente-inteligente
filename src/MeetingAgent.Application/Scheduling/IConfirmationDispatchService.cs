namespace MeetingAgent.Application.Scheduling;

public interface IConfirmationDispatchService
{
    Task<int> DispatchForTomorrowAsync(CancellationToken cancellationToken = default);
}
