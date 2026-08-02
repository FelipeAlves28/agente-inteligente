using MeetingAgent.Application.Messaging;

namespace MeetingAgent.Tests.Messaging.Fakes;

public sealed class FakeMessageDispatcher : IMessageDispatcher
{
    private readonly MessageDeliveryResult _result;

    public FakeMessageDispatcher(MessageDeliveryResult? result = null)
    {
        _result = result ?? MessageDeliveryResult.Delivered("fake-id");
    }

    public List<OutboundMessage> SentMessages { get; } = new();

    public Task<MessageDeliveryResult> SendAsync(OutboundMessage message, CancellationToken cancellationToken = default)
    {
        SentMessages.Add(message);
        return Task.FromResult(_result);
    }
}
