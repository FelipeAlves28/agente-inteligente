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

    /// <summary>
    /// Token de verificação do webhook, definido em Meta → WhatsApp → Configuration.
    /// A Meta o reenvia no handshake inicial (hub.verify_token).
    /// </summary>
    public string? VerifyToken { get; set; }

    /// <summary>
    /// Segredo do app (Meta → App Settings → Basic). Quando preenchido, a assinatura
    /// X-Hub-Signature-256 das entregas do webhook é validada.
    /// </summary>
    public string? AppSecret { get; set; }

    public string ApiVersion { get; set; } = "v21.0";

    public string BaseUrl { get; set; } = "https://graph.facebook.com";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(AccessToken) && !string.IsNullOrWhiteSpace(PhoneNumberId);
}
