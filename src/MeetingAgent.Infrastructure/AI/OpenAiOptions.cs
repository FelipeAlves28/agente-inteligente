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

    /// <summary>Modelo de transcrição (STT) para áudio em pt-BR (RF52/RNF19).</summary>
    public string TranscriptionModel { get; set; } = "whisper-1";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}
