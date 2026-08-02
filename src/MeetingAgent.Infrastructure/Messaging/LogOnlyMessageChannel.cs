using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Conversations;
using Microsoft.Extensions.Logging;

namespace MeetingAgent.Infrastructure.Messaging;

/// <summary>
/// Canal de fallback (RNF07) usado quando o provedor real não está configurado.
/// Registra a mensagem em log e reporta entrega simulada, mantendo o fluxo do
/// agente funcional para demonstração sem credenciais.
/// </summary>
public sealed class LogOnlyMessageChannel : IMessageChannel
{
    private readonly ILogger<LogOnlyMessageChannel> _logger;

    public LogOnlyMessageChannel(MessageChannel channel, ILogger<LogOnlyMessageChannel> logger)
    {
        Channel = channel;
        _logger = logger;
    }

    public MessageChannel Channel { get; }

    public Task<MessageDeliveryResult> SendAsync(OutboundMessage message, CancellationToken cancellationToken = default)
    {
        _logger.LogWarning(
            "Canal {Channel} não configurado. Entrega simulada para {Destination}: {Content}",
            Channel,
            message.Destination,
            message.Content);

        return Task.FromResult(MessageDeliveryResult.Delivered("simulated"));
    }
}
