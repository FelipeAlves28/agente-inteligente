namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

public sealed class WahaOptions
{
    public const string SectionName = "Waha";

    public string? BaseUrl { get; set; }

    public string? ApiKey { get; set; }

    public string Session { get; set; } = "default";

    public string? HmacKey { get; set; }

    public bool ResolveChatId { get; set; } = true;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(BaseUrl) && !string.IsNullOrWhiteSpace(ApiKey);
}
