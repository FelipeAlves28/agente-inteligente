using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Tests.Messaging.Fakes;

namespace MeetingAgent.Tests.Messaging;

public sealed class MessageDispatcherTests
{
    [Fact]
    public async Task SendAsync_ShouldRouteToChannelMatchingTheMessageChannel()
    {
        var whatsApp = new FakeMessageChannel(MessageChannel.WhatsApp);
        var email = new FakeMessageChannel(MessageChannel.Email);
        var dispatcher = new MessageDispatcher(new IMessageChannel[] { whatsApp, email });
        var message = new OutboundMessage(MessageChannel.Email, "cliente@acme.com", "Olá");

        var result = await dispatcher.SendAsync(message);

        Assert.True(result.IsDelivered);
        Assert.Single(email.SentMessages);
        Assert.Empty(whatsApp.SentMessages);
    }

    [Fact]
    public async Task SendAsync_WhenNoChannelRegisteredForMessage_ShouldReturnFailure()
    {
        var email = new FakeMessageChannel(MessageChannel.Email);
        var dispatcher = new MessageDispatcher(new IMessageChannel[] { email });
        var message = new OutboundMessage(MessageChannel.WhatsApp, "+5511999990001", "Olá");

        var result = await dispatcher.SendAsync(message);

        Assert.False(result.IsDelivered);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }

    [Fact]
    public void Constructor_WhenTwoChannelsShareTheSameKind_ShouldThrow()
    {
        var first = new FakeMessageChannel(MessageChannel.WhatsApp);
        var second = new FakeMessageChannel(MessageChannel.WhatsApp);

        Assert.Throws<InvalidOperationException>(
            () => new MessageDispatcher(new IMessageChannel[] { first, second }));
    }
}
