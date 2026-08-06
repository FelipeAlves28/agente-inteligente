using MeetingAgent.Application.Abstractions;
using MeetingAgent.Domain.Common;
using MeetingAgent.Domain.Repositories;

namespace MeetingAgent.Application.Notifications;

public sealed class NotificationAppService : INotificationAppService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IClock _clock;

    public NotificationAppService(INotificationRepository notificationRepository, IClock clock)
    {
        _notificationRepository = notificationRepository;
        _clock = clock;
    }

    public async Task<IReadOnlyList<NotificationListItemDto>> GetForUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        var notifications = await _notificationRepository.ListForImplanterAsync(userId, cancellationToken);

        return notifications
            .Select(notification => new NotificationListItemDto(
                notification.Id,
                notification.MeetingId,
                notification.Reason,
                notification.Message,
                _clock.ToLocal(notification.CreatedAtUtc),
                notification.IsRead))
            .ToList();
    }

    public Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken = default)
        => _notificationRepository.CountUnreadForImplanterAsync(userId, cancellationToken);

    public async Task MarkAsReadAsync(int notificationId, string userId, CancellationToken cancellationToken = default)
    {
        var notification = await _notificationRepository.GetByIdAsync(notificationId, cancellationToken);

        if (notification is null || notification.ImplanterUserId != userId)
            throw new NotFoundException("Notificação não encontrada.");

        notification.MarkAsRead();
        await _notificationRepository.SaveChangesAsync(cancellationToken);
    }
}
