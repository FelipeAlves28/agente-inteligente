namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

/// <summary>
/// Configuração da WhatsApp Cloud API (Meta). Sem credenciais, o canal recorre
/// ao fallback de log (RNF07).
/// </summary>
public sealed class WhatsAppOptions
{
    public const string SectionName = "WhatsApp";

    public string? AccessToken { get; set; }

    public string? PhoneNumberId { get; set; }

    public string ApiVersion { get; set; } = "v21.0";

    public string BaseUrl { get; set; } = "https://graph.facebook.com";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(AccessToken) && !string.IsNullOrWhiteSpace(PhoneNumberId);
}
