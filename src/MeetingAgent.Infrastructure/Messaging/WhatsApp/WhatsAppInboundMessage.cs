namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

/// <summary>
/// Mensagem de texto recebida do cliente pela WhatsApp Cloud API (Meta).
/// </summary>
public sealed record WhatsAppInboundMessage(string From, string Text);
