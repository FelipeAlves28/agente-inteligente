using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Tests.Messaging.Fakes;

public sealed class FakeMessageChannel : IMessageChannel
{
    private readonly MessageDeliveryResult _result;

    public FakeMessageChannel(MessageChannel channel, MessageDeliveryResult? result = null)
    {
        Channel = channel;
        _result = result ?? MessageDeliveryResult.Delivered("fake-id");
    }

    public MessageChannel Channel { get; }

    public List<OutboundMessage> SentMessages { get; } = new();

    public Task<MessageDeliveryResult> SendAsync(OutboundMessage message, CancellationToken cancellationToken = default)
    {
        SentMessages.Add(message);
        return Task.FromResult(_result);
    }
}
