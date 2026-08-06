using MeetingAgent.Application.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Infrastructure.Messaging.WhatsApp;

/// <summary>
/// Baixa o áudio recebido a partir da URL de mídia do WAHA (RF51), enviando a X-Api-Key
/// quando configurada. Os bytes ficam apenas em memória (RNF20). Qualquer falha resulta em
/// null, que o fluxo trata como falha de transcrição (RF60/RNF07).
/// </summary>
public sealed class WahaMediaDownloader : IWhatsAppMediaDownloader
{
    private readonly HttpClient _httpClient;
    private readonly WahaOptions _options;
    private readonly ILogger<WahaMediaDownloader> _logger;

    public WahaMediaDownloader(
        HttpClient httpClient,
        IOptions<WahaOptions> options,
        ILogger<WahaMediaDownloader> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<InboundAudio?> DownloadAsync(WahaInboundAudio audio, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, audio.MediaUrl);
            if (!string.IsNullOrWhiteSpace(_options.ApiKey))
                request.Headers.Add("X-Api-Key", _options.ApiKey);

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Falha ao baixar áudio do WAHA: {Status}.", (int)response.StatusCode);
                return null;
            }

            var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            if (content.Length == 0)
                return null;

            return new InboundAudio(content, audio.MimeType);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Erro ao baixar áudio do WAHA.");
            return null;
        }
    }
}
