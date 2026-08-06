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
    public void Parse_WhenSenderUsesLidAddressing_ShouldResolvePhoneFromSenderAlt()
    {
        // Payload real do engine GOWS: o "from" é um id opaco (@lid) e o telefone
        // fica em payload._data.Info.SenderAlt (@s.whatsapp.net).
        const string payload = """
        {
          "event": "message",
          "session": "01tec-develop-phone-001",
          "payload": {
            "id": "false_251809687945353@lid_ACE12BE99",
            "from": "251809687945353@lid",
            "fromMe": false,
            "body": "Olá",
            "_data": {
              "Info": {
                "Chat": "251809687945353@lid",
                "Sender": "251809687945353@lid",
                "IsGroup": false,
                "SenderAlt": "554191937037@s.whatsapp.net"
              }
            }
          }
        }
        """;

        var messages = WahaInboundParser.Parse(payload);

        var message = Assert.Single(messages);
        Assert.Equal("554191937037", message.From);
        Assert.Equal("Olá", message.Text);
    }

    [Fact]
    public void Parse_WhenLidGroupMessage_ShouldBeIgnored()
    {
        const string payload = """
        {
          "event": "message",
          "payload": {
            "from": "123456@lid",
            "fromMe": false,
            "body": "Olá grupo",
            "_data": {
              "Info": {
                "IsGroup": true,
                "SenderAlt": "554191937037@s.whatsapp.net"
              }
            }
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

    [Fact]
    public void Parse_WhenPayloadHasVoiceMessage_ShouldReturnAudioReference()
    {
        // RF51: áudio (ptt) chega com body vazio e a mídia em payload.media.
        const string payload = """
        {
          "event": "message",
          "payload": {
            "from": "5511999990001@c.us",
            "fromMe": false,
            "body": "",
            "hasMedia": true,
            "media": {
              "url": "http://waha:3000/api/files/false_5511999990001.oga",
              "mimetype": "audio/ogg; codecs=opus"
            }
          }
        }
        """;

        var message = Assert.Single(WahaInboundParser.Parse(payload));

        Assert.Equal("5511999990001", message.From);
        Assert.True(message.IsAudio);
        Assert.Equal("http://waha:3000/api/files/false_5511999990001.oga", message.Audio!.MediaUrl);
        Assert.Equal("audio/ogg; codecs=opus", message.Audio!.MimeType);
        Assert.Null(message.Text);
    }

    [Fact]
    public void Parse_WhenAudioIsFromGroup_ShouldBeIgnored()
    {
        const string payload = """
        {
          "event": "message",
          "payload": {
            "from": "5511999990001-123@g.us",
            "fromMe": false,
            "media": { "url": "http://waha/api/files/a.oga", "mimetype": "audio/ogg" }
          }
        }
        """;

        Assert.Empty(WahaInboundParser.Parse(payload));
    }

    [Fact]
    public void Parse_WhenMediaIsNotAudio_ShouldBeIgnored()
    {
        // Mídia não-áudio (ex.: imagem) sem texto não gera mensagem processável.
        const string payload = """
        {
          "event": "message",
          "payload": {
            "from": "5511999990001@c.us",
            "fromMe": false,
            "body": "",
            "hasMedia": true,
            "media": { "url": "http://waha/api/files/a.jpg", "mimetype": "image/jpeg" }
          }
        }
        """;

        Assert.Empty(WahaInboundParser.Parse(payload));
    }
}
