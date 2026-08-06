using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Processa a resposta do cliente, decide a ação e responde pelo canal (RF05/RF06/RF07/RF09).
/// </summary>
public interface IConversationFlowService
{
    /// <summary>
    /// Processa uma resposta recebida por webhook, resolvendo a reunião pelo endereço do
    /// remetente. Retorna null quando o canal não é suportado ou nenhuma reunião ativa casa.
    /// </summary>
    Task<ConversationFlowResult?> ProcessInboundReplyAsync(
        MessageChannel channel,
        string senderAddress,
        string message,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Processa um áudio recebido por webhook: transcreve (RF51/RF52) e, quando a transcrição
    /// é confiável, aplica o mesmo fluxo das mensagens de texto (RG-CANAL), marcando a mensagem
    /// como áudio no histórico (RF59). Em baixa confiança pede repetição (RF55/RF56); em falha,
    /// pede reenvio ou texto (RF60). Retorna null quando o canal não é suportado ou nenhuma
    /// reunião ativa casa com o remetente.
    /// </summary>
    Task<ConversationFlowResult?> ProcessInboundAudioReplyAsync(
        MessageChannel channel,
        string senderAddress,
        InboundAudio audio,
        CancellationToken cancellationToken = default);
}
