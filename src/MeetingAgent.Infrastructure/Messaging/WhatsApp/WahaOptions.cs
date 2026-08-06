namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

/// <summary>
/// Configuração do WAHA (WhatsApp HTTP API). Sem credenciais, o canal recorre
/// ao fallback de log (RNF07). Os segredos ficam fora do repositório: User Secrets
/// em desenvolvimento e variáveis de ambiente / App Settings em produção (RNF08).
/// </summary>
public sealed class WahaOptions
{
    public const string SectionName = "Waha";

    /// <summary>
    /// Endereço da instância do WAHA (ex.: http://localhost:3000).
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>
    /// Chave enviada no header X-Api-Key das chamadas ao WAHA.
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>
    /// Nome da sessão do WhatsApp Web mantida pelo WAHA.
    /// </summary>
    public string Session { get; set; } = "default";

    /// <summary>
    /// Segredo do HMAC dos webhooks (WHATSAPP_HOOK_HMAC_KEY). Quando preenchido, a
    /// assinatura X-Webhook-Hmac (HMAC-SHA512) de cada entrega é validada.
    /// </summary>
    public string? HmacKey { get; set; }

    /// <summary>
    /// Quando verdadeiro, resolve o chatId pelo endpoint check-exists antes de enviar
    /// (recomendado para números brasileiros, por causa do nono dígito). Desligado,
    /// monta o chatId direto a partir dos dígitos do telefone.
    /// </summary>
    public bool ResolveChatId { get; set; } = true;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(BaseUrl) && !string.IsNullOrWhiteSpace(ApiKey);
}
