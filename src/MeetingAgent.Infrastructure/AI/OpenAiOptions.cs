namespace MeetingAgent.Infrastructure.AI;

/// <summary>
/// Configuração de acesso à OpenAI. Quando a chave não está definida, o sistema
/// recorre aos geradores/classificadores por template (RNF07).
/// </summary>
public sealed class OpenAiOptions
{
    public const string SectionName = "OpenAI";

    /// <summary>Chave de API. Vazia desabilita a IA e ativa o fallback.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Modelo de chat utilizado.</summary>
    public string Model { get; set; } = "gpt-4o-mini";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}
