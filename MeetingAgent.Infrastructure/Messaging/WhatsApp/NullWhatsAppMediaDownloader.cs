using MeetingAgent.Application.Messaging;

namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

public sealed class NullWhatsAppMediaDownloader : IWhatsAppMediaDownloader
{
    public Task<InboundAudio?> DownloadAsync(WahaInboundAudio audio, CancellationToken cancellationToken = default)
        => Task.FromResult<InboundAudio?>(null);
}
