namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

public sealed record WahaInboundMessage(string From, string? Text, WahaInboundAudio? Audio = null)
{
    public bool IsAudio => Audio is not null;
}

public sealed record WahaInboundAudio(string MediaUrl, string MimeType);
