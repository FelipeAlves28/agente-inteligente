using System.Text.Json;

namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

/// <summary>
/// Extrai as mensagens de texto do payload do webhook da WhatsApp Cloud API.
/// Ignora eventos de status de entrega e tipos de mensagem não textuais, e nunca
/// lança: um payload malformado resulta em lista vazia (a Meta reenvia em erro).
/// </summary>
public static class WhatsAppInboundParser
{
    public static IReadOnlyList<WhatsAppInboundMessage> Parse(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
            return Array.Empty<WhatsAppInboundMessage>();

        var messages = new List<WhatsAppInboundMessage>();

        try
        {
            using var document = JsonDocument.Parse(payload);

            if (!document.RootElement.TryGetProperty("entry", out var entries)
                || entries.ValueKind != JsonValueKind.Array)
                return messages;

            foreach (var entry in entries.EnumerateArray())
            {
                if (!entry.TryGetProperty("changes", out var changes) || changes.ValueKind != JsonValueKind.Array)
                    continue;

                foreach (var change in changes.EnumerateArray())
                    CollectTextMessages(change, messages);
            }
        }
        catch (JsonException)
        {
            return Array.Empty<WhatsAppInboundMessage>();
        }

        return messages;
    }

    private static void CollectTextMessages(JsonElement change, List<WhatsAppInboundMessage> messages)
    {
        if (!change.TryGetProperty("value", out var value)
            || !value.TryGetProperty("messages", out var inbound)
            || inbound.ValueKind != JsonValueKind.Array)
            return;

        foreach (var message in inbound.EnumerateArray())
        {
            if (!message.TryGetProperty("type", out var type) || type.GetString() != "text")
                continue;

            if (!message.TryGetProperty("from", out var from)
                || !message.TryGetProperty("text", out var text)
                || !text.TryGetProperty("body", out var body))
                continue;

            var sender = from.GetString();
            var content = body.GetString();

            if (!string.IsNullOrWhiteSpace(sender) && !string.IsNullOrWhiteSpace(content))
                messages.Add(new WhatsAppInboundMessage(sender!, content!));
        }
    }
}
