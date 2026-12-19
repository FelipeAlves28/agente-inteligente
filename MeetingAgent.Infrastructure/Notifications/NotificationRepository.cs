using MeetingAgent.Domain.Notifications;
using MeetingAgent.Domain.Repositories;
using MeetingAgent.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MeetingAgent.Infrastructure.Notifications;

public sealed class NotificationRepository : INotificationRepository
{
    private readonly AppDbContext _dbContext;

    public NotificationRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(Notification notification, CancellationToken cancellationToken = default)
        => await _dbContext.Notifications.AddAsync(notification, cancellationToken);

    public async Task<IReadOnlyList<Notification>> ListForImplanterAsync(string implanterUserId, CancellationToken cancellationToken = default)
        => await _dbContext.Notifications
            .AsNoTracking()
            .Where(notification => notification.ImplanterUserId == implanterUserId)
            .OrderByDescending(notification => notification.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<int> CountUnreadForImplanterAsync(string implanterUserId, CancellationToken cancellationToken = default)
        => await _dbContext.Notifications
            .CountAsync(notification => notification.ImplanterUserId == implanterUserId && !notification.IsRead, cancellationToken);

    public async Task<Notification?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await _dbContext.Notifications.FirstOrDefaultAsync(notification => notification.Id == id, cancellationToken);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => await _dbContext.SaveChangesAsync(cancellationToken);
}
