using System.Text.Json;

namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

/// <summary>
/// Extrai as mensagens (texto e áudio) do payload do webhook do WAHA. Considera apenas o
/// evento "message", ignora as próprias mensagens (fromMe) e mensagens de grupo.
/// O telefone do remetente vem de "from" em conversas diretas (@c.us) ou, no
/// endereçamento LID do engine GOWS, de payload._data.Info.SenderAlt
/// (@s.whatsapp.net). Áudios (RF51) trazem a referência da mídia em payload.media
/// (url + mimetype audio/*). Nunca lança: um payload malformado resulta em lista vazia
/// (o WAHA reentrega em erro).
/// </summary>
public static class WahaInboundParser
{
    private const string MessageEvent = "message";
    private const string DirectChatSuffix = "@c.us";
    private const string GroupChatSuffix = "@g.us";
    private const string WhatsAppUserSuffix = "@s.whatsapp.net";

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

        if (IsGroupMessage(payloadElement))
            return;

        var phone = ResolveSenderPhone(payloadElement);
        if (phone.Length == 0)
            return;

        // Áudio (RF51): a mídia de voz tem prioridade; o "body" costuma vir vazio nesse caso.
        if (TryGetAudio(payloadElement, out var audio))
        {
            messages.Add(new WahaInboundMessage(phone, null, audio));
            return;
        }

        var text = payloadElement.TryGetProperty("body", out var body) ? body.GetString() : null;
        if (string.IsNullOrWhiteSpace(text))
            return;

        messages.Add(new WahaInboundMessage(phone, text!));
    }

    private static bool TryGetAudio(JsonElement payload, out WahaInboundAudio audio)
    {
        audio = null!;

        if (!payload.TryGetProperty("media", out var media) || media.ValueKind != JsonValueKind.Object)
            return false;

        if (!media.TryGetProperty("url", out var url) || url.GetString() is not { Length: > 0 } mediaUrl)
            return false;

        var mimeType = media.TryGetProperty("mimetype", out var mime) ? mime.GetString() : null;
        if (string.IsNullOrWhiteSpace(mimeType)
            || !mimeType.StartsWith("audio", StringComparison.OrdinalIgnoreCase))
            return false;

        audio = new WahaInboundAudio(mediaUrl, mimeType);
        return true;
    }

    private static bool IsGroupMessage(JsonElement payload)
    {
        if (payload.TryGetProperty("from", out var from)
            && from.GetString() is { } sender
            && sender.EndsWith(GroupChatSuffix, StringComparison.Ordinal))
            return true;

        return TryGetInfo(payload, out var info)
            && info.TryGetProperty("IsGroup", out var isGroup)
            && isGroup.ValueKind == JsonValueKind.True;
    }

    private static string ResolveSenderPhone(JsonElement payload)
    {
        if (payload.TryGetProperty("from", out var from)
            && from.GetString() is { } sender
            && sender.EndsWith(DirectChatSuffix, StringComparison.Ordinal))
            return Digits(sender);

        // Endereçamento LID (engine GOWS): o "from" é um id opaco (@lid) e o telefone
        // real fica em payload._data.Info.SenderAlt (@s.whatsapp.net).
        if (TryGetInfo(payload, out var info)
            && info.TryGetProperty("SenderAlt", out var senderAlt)
            && senderAlt.GetString() is { } alt
            && alt.EndsWith(WhatsAppUserSuffix, StringComparison.Ordinal))
            return Digits(alt);

        return string.Empty;
    }

    private static bool TryGetInfo(JsonElement payload, out JsonElement info)
    {
        info = default;
        return payload.TryGetProperty("_data", out var data)
            && data.ValueKind == JsonValueKind.Object
            && data.TryGetProperty("Info", out info)
            && info.ValueKind == JsonValueKind.Object;
    }

    private static string Digits(string value)
        => new(value.Where(char.IsDigit).ToArray());
}
