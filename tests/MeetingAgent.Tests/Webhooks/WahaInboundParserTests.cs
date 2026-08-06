using MeetingAgent.Infrastructure.Messaging.WhatsApp;

namespace MeetingAgent.Tests.Webhooks;

public sealed class WahaInboundParserTests
{
    [Fact]
    public void Parse_WhenPayloadHasTextMessage_ShouldReturnPhoneDigitsAndBody()
    {
        const string payload = """
        {
          "event": "message",
          "session": "default",
          "payload": {
            "id": "false_5511999990001@c.us_ABC",
            "from": "5511999990001@c.us",
            "fromMe": false,
            "body": "Sim, confirmo!"
          }
        }
        """;

        var messages = WahaInboundParser.Parse(payload);

        var message = Assert.Single(messages);
        Assert.Equal("5511999990001", message.From);
        Assert.Equal("Sim, confirmo!", message.Text);
    }

    [Fact]
    public void Parse_WhenMessageIsFromMe_ShouldBeIgnored()
    {
        const string payload = """
        {
          "event": "message",
          "payload": {
            "from": "5511999990001@c.us",
            "fromMe": true,
            "body": "Mensagem enviada pelo agente"
          }
        }
        """;

        Assert.Empty(WahaInboundParser.Parse(payload));
    }

    [Fact]
    public void Parse_WhenEventIsNotMessage_ShouldBeIgnored()
    {
        const string payload = """
        {
          "event": "message.ack",
          "payload": {
            "from": "5511999990001@c.us",
            "body": "Sim, confirmo!"
          }
        }
        """;

        Assert.Empty(WahaInboundParser.Parse(payload));
    }

    [Fact]
    public void Parse_WhenMessageIsFromGroup_ShouldBeIgnored()
    {
        const string payload = """
        {
          "event": "message",
          "payload": {
            "from": "5511999990001-123456@g.us",
            "fromMe": false,
            "body": "Olá pessoal"
          }
        }
        """;

        Assert.Empty(WahaInboundParser.Parse(payload));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{ not valid json")]
    public void Parse_WhenPayloadIsInvalid_ShouldReturnEmpty(string payload)
    {
        Assert.Empty(WahaInboundParser.Parse(payload));
    }
}
