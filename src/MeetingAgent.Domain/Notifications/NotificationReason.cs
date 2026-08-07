namespace MeetingAgent.Domain.Notifications;

/// <summary>
/// Motivo pelo qual o implantador foi notificado sobre uma reunião.
/// </summary>
public enum NotificationReason
{
    EscalatedToHuman = 0,
    ClientCancelled = 1,
    ClientNoResponse = 2,

    /// <summary>Falha ao registrar a confirmação no Google Calendar (RF65).</summary>
    ConfirmationFailed = 3
}
