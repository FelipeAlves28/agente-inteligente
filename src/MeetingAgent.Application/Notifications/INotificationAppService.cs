namespace MeetingAgent.Application.Notifications;

/// <summary>
/// Consulta e gestão das notificações exibidas no painel do implantador.
/// </summary>
public interface INotificationAppService
{
    Task<IReadOnlyList<NotificationListItemDto>> GetForUserAsync(string userId, CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken = default);

    Task MarkAsReadAsync(int notificationId, string userId, CancellationToken cancellationToken = default);
}
