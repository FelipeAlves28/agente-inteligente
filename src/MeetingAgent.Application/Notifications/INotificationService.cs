using MeetingAgent.Domain.Notifications;

namespace MeetingAgent.Application.Notifications;

/// <summary>
/// Notifica o implantador quando uma reunião passa a exigir atenção humana,
/// registrando o aviso no painel e, quando possível, enviando por e-mail.
/// </summary>
public interface INotificationService
{
    Task NotifyImplanterAsync(
        int meetingId,
        string implanterUserId,
        NotificationReason reason,
        string details,
        CancellationToken cancellationToken = default);
}
