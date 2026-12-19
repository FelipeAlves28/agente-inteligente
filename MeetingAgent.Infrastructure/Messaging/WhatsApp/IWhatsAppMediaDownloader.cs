using MeetingAgent.Application.Messaging;

namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

public interface IWhatsAppMediaDownloader
{
    Task<InboundAudio?> DownloadAsync(WahaInboundAudio audio, CancellationToken cancellationToken = default);
}
