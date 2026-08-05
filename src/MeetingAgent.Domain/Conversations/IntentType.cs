namespace MeetingAgent.Domain.Conversations;

/// <summary>
/// Intenção identificada na resposta do cliente (RF05).
/// </summary>
public enum IntentType
{
    Confirm = 0,
    Reschedule = 1,
    Cancel = 2,
    Question = 3,
    DelayNotice = 4,
    NotUnderstood = 5,

    /// <summary>Saudação/cumprimento do cliente (RF30). Não altera o estado da reunião (RG-SAUD.1).</summary>
    Greeting = 6
}
