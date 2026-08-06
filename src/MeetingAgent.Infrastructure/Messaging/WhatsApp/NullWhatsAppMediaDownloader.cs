using MeetingAgent.Application.Messaging;

namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

/// <summary>
/// Downloader inativo (WAHA não configurado). Sempre retorna null, levando o fluxo a tratar
/// o áudio como falha de transcrição (RF60/RNF07).
/// </summary>
public sealed class NullWhatsAppMediaDownloader : IWhatsAppMediaDownloader
{
    public Task<InboundAudio?> DownloadAsync(WahaInboundAudio audio, CancellationToken cancellationToken = default)
        => Task.FromResult<InboundAudio?>(null);
}
