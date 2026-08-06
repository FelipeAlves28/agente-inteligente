namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

/// <summary>
/// Mensagem recebida do cliente pelo webhook do WAHA. <see cref="From"/> traz apenas os
/// dígitos do telefone (sem o sufixo @c.us). Mensagens de texto trazem <see cref="Text"/>;
/// mensagens de voz trazem <see cref="Audio"/> com a referência da mídia a baixar (RF51).
/// </summary>
public sealed record WahaInboundMessage(string From, string? Text, WahaInboundAudio? Audio = null)
{
    public bool IsAudio => Audio is not null;
}

/// <summary>
/// Referência a um áudio recebido pelo WAHA: a URL da mídia (na própria instância do WAHA)
/// e o mimetype declarado. Baixado sob demanda antes da transcrição (RF51/RNF20).
/// </summary>
public sealed record WahaInboundAudio(string MediaUrl, string MimeType);
