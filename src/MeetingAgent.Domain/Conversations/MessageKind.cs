namespace MeetingAgent.Domain.Conversations;

/// <summary>
/// Natureza de uma mensagem no histórico da conversa, usada para diferenciar os envios (RF36).
/// </summary>
public enum MessageKind
{
    /// <summary>Resposta recebida do cliente.</summary>
    ClientReply = 0,

    /// <summary>Resposta genérica do agente na conversa (saudação, dúvida, confirmação de presença).</summary>
    AgentReply = 1,

    /// <summary>Confirmação enviada automaticamente pela rotina do agente.</summary>
    AutomaticConfirmation = 2,

    /// <summary>Confirmação enviada manualmente pelo administrador.</summary>
    ManualConfirmation = 3,

    /// <summary>Lembrete pré-reunião.</summary>
    Reminder = 4,

    /// <summary>Proposta ou confirmação de reagendamento.</summary>
    Reschedule = 5,

    /// <summary>Transcrição de um áudio recebido do cliente (RF59). Identifica que a mensagem original foi um áudio.</summary>
    ClientAudio = 6
}
