using MeetingAgent.Domain.Notifications;

namespace MeetingAgent.Domain.Repositories;

public interface INotificationRepository
{
    Task AddAsync(Notification notification, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Notification>> ListForImplanterAsync(string implanterUserId, CancellationToken cancellationToken = default);

    Task<int> CountUnreadForImplanterAsync(string implanterUserId, CancellationToken cancellationToken = default);

    Task<Notification?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
