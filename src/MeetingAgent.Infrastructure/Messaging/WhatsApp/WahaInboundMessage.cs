namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

/// <summary>
/// Mensagem de texto recebida do cliente pelo webhook do WAHA. <see cref="From"/> traz
/// apenas os dígitos do telefone (sem o sufixo @c.us).
/// </summary>
public sealed record WahaInboundMessage(string From, string Text);
