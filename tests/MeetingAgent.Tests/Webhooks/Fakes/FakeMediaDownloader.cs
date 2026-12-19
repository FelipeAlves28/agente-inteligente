using MeetingAgent.Application.Messaging;
using MeetingAgent.Infrastructure.Messaging.WhatsApp;

namespace MeetingAgent.Tests.Webhooks.Fakes;

public sealed class FakeMediaDownloader : IWhatsAppMediaDownloader
{
    private readonly InboundAudio? _audio;

    public FakeMediaDownloader(InboundAudio? audio = null) => _audio = audio;

    public Task<InboundAudio?> DownloadAsync(WahaInboundAudio audio, CancellationToken cancellationToken = default)
        => Task.FromResult(_audio);
}
