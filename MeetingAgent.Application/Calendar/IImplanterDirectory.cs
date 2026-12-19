namespace MeetingAgent.Application.Calendar;

public interface IImplanterDirectory
{
    Task<IReadOnlyList<ImplanterInfo>> GetImplantersAsync(CancellationToken cancellationToken = default);

    Task<ImplanterInfo?> GetImplanterAsync(string userId, CancellationToken cancellationToken = default);
}
