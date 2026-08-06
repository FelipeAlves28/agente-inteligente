using System.Text.Json;

namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

/// <summary>
/// Extrai as mensagens de texto do payload do webhook do WAHA. Considera apenas o
/// evento "message" de conversas diretas (@c.us), ignora as próprias mensagens
/// (fromMe) e mensagens de grupo. Nunca lança: um payload malformado resulta em
/// lista vazia (o WAHA reentrega em erro).
/// </summary>
public static class WahaInboundParser
{
    private const string MessageEvent = "message";
    private const string DirectChatSuffix = "@c.us";

    public static IReadOnlyList<WahaInboundMessage> Parse(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
            return Array.Empty<WahaInboundMessage>();

        var messages = new List<WahaInboundMessage>();

        try
        {
            using var document = JsonDocument.Parse(payload);
            Collect(document.RootElement, messages);
        }
        catch (JsonException)
        {
            return Array.Empty<WahaInboundMessage>();
        }

        return messages;
    }

    private static void Collect(JsonElement element, List<WahaInboundMessage> messages)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
                Collect(item, messages);
            return;
        }

        if (element.ValueKind != JsonValueKind.Object)
            return;

        if (element.TryGetProperty("event", out var @event) && @event.GetString() != MessageEvent)
            return;

        if (!element.TryGetProperty("payload", out var payloadElement)
            || payloadElement.ValueKind != JsonValueKind.Object)
            return;

        if (payloadElement.TryGetProperty("fromMe", out var fromMe)
            && fromMe.ValueKind == JsonValueKind.True)
            return;

        if (!payloadElement.TryGetProperty("from", out var from)
            || !payloadElement.TryGetProperty("body", out var body))
            return;

        var sender = from.GetString();
        var text = body.GetString();

        if (string.IsNullOrWhiteSpace(sender)
            || string.IsNullOrWhiteSpace(text)
            || !sender.EndsWith(DirectChatSuffix, StringComparison.Ordinal))
            return;

        var phone = new string(sender.Where(char.IsDigit).ToArray());
        if (phone.Length > 0)
            messages.Add(new WahaInboundMessage(phone, text!));
    }
}
