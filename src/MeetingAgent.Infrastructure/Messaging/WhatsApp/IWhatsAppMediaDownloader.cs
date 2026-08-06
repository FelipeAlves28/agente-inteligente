using MeetingAgent.Application.Messaging;

namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

/// <summary>
/// Baixa a mídia de áudio referenciada em um webhook do WAHA (RF51). Retorna null quando a
/// mídia não pôde ser baixada; o chamador trata a ausência como falha de transcrição (RF60).
/// </summary>
public interface IWhatsAppMediaDownloader
{
    Task<InboundAudio?> DownloadAsync(WahaInboundAudio audio, CancellationToken cancellationToken = default);
}
