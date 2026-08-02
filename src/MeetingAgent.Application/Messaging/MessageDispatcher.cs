using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.Messaging;

/// <summary>
/// Roteia cada mensagem para o canal responsável pelo seu tipo (RF02),
/// falhando de forma explícita quando não há canal registrado para o destino.
/// </summary>
public sealed class MessageDispatcher : IMessageDispatcher
{
    private readonly IReadOnlyDictionary<MessageChannel, IMessageChannel> _channels;

    public MessageDispatcher(IEnumerable<IMessageChannel> channels)
    {
        var registry = new Dictionary<MessageChannel, IMessageChannel>();

        foreach (var channel in channels)
        {
            if (!registry.TryAdd(channel.Channel, channel))
                throw new InvalidOperationException($"Há mais de um canal registrado para {channel.Channel}.");
        }

        _channels = registry;
    }

    public Task<MessageDeliveryResult> SendAsync(OutboundMessage message, CancellationToken cancellationToken = default)
    {
        if (!_channels.TryGetValue(message.Channel, out var channel))
            return Task.FromResult(MessageDeliveryResult.Failed($"Nenhum canal registrado para {message.Channel}."));

        return channel.SendAsync(message, cancellationToken);
    }
}
