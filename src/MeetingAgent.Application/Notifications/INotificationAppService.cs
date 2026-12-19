namespace MeetingAgent.Application.Notifications;

public interface INotificationAppService
{
    Task<IReadOnlyList<NotificationListItemDto>> GetForUserAsync(string userId, CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken = default);

    Task MarkAsReadAsync(int notificationId, string userId, CancellationToken cancellationToken = default);
}
