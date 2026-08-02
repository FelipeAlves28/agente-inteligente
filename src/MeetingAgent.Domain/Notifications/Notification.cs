namespace MeetingAgent.Domain.Notifications;

/// <summary>
/// Aviso destinado ao implantador quando uma reunião exige atenção humana.
/// </summary>
public sealed class Notification
{
    public int Id { get; private set; }
    public string ImplanterUserId { get; private set; } = string.Empty;
    public int MeetingId { get; private set; }
    public NotificationReason Reason { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public bool IsRead { get; private set; }
    public DateTime? ReadAtUtc { get; private set; }

    private Notification()
    {
    }

    public Notification(string implanterUserId, int meetingId, NotificationReason reason, string message)
    {
        if (string.IsNullOrWhiteSpace(implanterUserId))
            throw new ArgumentException("O implantador é obrigatório.", nameof(implanterUserId));

        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("A mensagem da notificação é obrigatória.", nameof(message));

        ImplanterUserId = implanterUserId;
        MeetingId = meetingId;
        Reason = reason;
        Message = message;
        CreatedAtUtc = DateTime.UtcNow;
        IsRead = false;
    }

    public void MarkAsRead()
    {
        if (IsRead)
            return;

        IsRead = true;
        ReadAtUtc = DateTime.UtcNow;
    }
}
