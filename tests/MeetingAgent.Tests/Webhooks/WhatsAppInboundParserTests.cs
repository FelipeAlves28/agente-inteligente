using MeetingAgent.Infrastructure.Messaging.WhatsApp;

namespace MeetingAgent.Tests.Webhooks;

public sealed class WhatsAppInboundParserTests
{
    [Fact]
    public void Parse_WhenPayloadHasTextMessage_ShouldReturnSenderAndBody()
    {
        const string payload = """
        {
          "object": "whatsapp_business_account",
          "entry": [{
            "changes": [{
              "field": "messages",
              "value": {
                "messaging_product": "whatsapp",
                "messages": [{
                  "from": "5511999990001",
                  "id": "wamid.ABC",
                  "type": "text",
                  "text": { "body": "Sim, confirmo!" }
                }]
              }
            }]
          }]
        }
        """;

        var messages = WhatsAppInboundParser.Parse(payload);

        var message = Assert.Single(messages);
        Assert.Equal("5511999990001", message.From);
        Assert.Equal("Sim, confirmo!", message.Text);
    }

    [Fact]
    public void Parse_WhenPayloadIsDeliveryStatus_ShouldReturnEmpty()
    {
        const string payload = """
        {
          "entry": [{
            "changes": [{
              "value": {
                "statuses": [{ "id": "wamid.ABC", "status": "delivered" }]
              }
            }]
          }]
        }
        """;

        var messages = WhatsAppInboundParser.Parse(payload);

        Assert.Empty(messages);
    }

    [Fact]
    public void Parse_WhenMessageIsNotText_ShouldBeIgnored()
    {
        const string payload = """
        {
          "entry": [{
            "changes": [{
              "value": {
                "messages": [{
                  "from": "5511999990001",
                  "type": "image",
                  "image": { "id": "media-123" }
                }]
              }
            }]
          }]
        }
        """;

        var messages = WhatsAppInboundParser.Parse(payload);

        Assert.Empty(messages);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{ not valid json")]
    public void Parse_WhenPayloadIsInvalid_ShouldReturnEmpty(string payload)
    {
        var messages = WhatsAppInboundParser.Parse(payload);

        Assert.Empty(messages);
    }
}
