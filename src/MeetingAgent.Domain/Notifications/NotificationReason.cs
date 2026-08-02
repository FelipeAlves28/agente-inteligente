namespace MeetingAgent.Domain.Notifications;

/// <summary>
/// Motivo pelo qual o implantador foi notificado sobre uma reunião.
/// </summary>
public enum NotificationReason
{
    EscalatedToHuman = 0,
    ClientCancelled = 1,
    ClientNoResponse = 2
}
