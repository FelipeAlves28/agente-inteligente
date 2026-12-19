using MeetingAgent.Application.AI;
using Microsoft.Extensions.Logging;
using OpenAI.Audio;

namespace MeetingAgent.Infrastructure.AI;

public sealed class OpenAiSpeechToTextService : ISpeechToTextService
{
    private readonly AudioClient _audioClient;
    private readonly ILogger<OpenAiSpeechToTextService> _logger;

    public OpenAiSpeechToTextService(AudioClient audioClient, ILogger<OpenAiSpeechToTextService> logger)
    {
        _audioClient = audioClient;
        _logger = logger;
    }

    public async Task<SpeechToTextResult> TranscribeAsync(
        SpeechToTextRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.IsEmpty)
            return SpeechToTextResult.Failed();

        try
        {
            using var stream = new MemoryStream(request.Audio, writable: false);
            var options = new AudioTranscriptionOptions { Language = request.Language };

            var transcription = await _audioClient.TranscribeAudioAsync(
                stream, ResolveFileName(request.MimeType), options, cancellationToken);

            var text = transcription.Value?.Text?.Trim() ?? string.Empty;

            return string.IsNullOrWhiteSpace(text)
                ? SpeechToTextResult.LowConfidence()
                : SpeechToTextResult.Transcribed(text);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Falha ao transcrever áudio (STT). Aplicando fallback de repetição (RF60).");
            return SpeechToTextResult.Failed();
        }
    }

    private static string ResolveFileName(string? mimeType)
    {
        var extension = (mimeType ?? string.Empty).ToLowerInvariant() switch
        {
            var mime when mime.Contains("ogg") => "ogg",
            var mime when mime.Contains("mpeg") || mime.Contains("mp3") => "mp3",
            var mime when mime.Contains("mp4") || mime.Contains("m4a") => "m4a",
            var mime when mime.Contains("wav") => "wav",
            var mime when mime.Contains("webm") => "webm",
            _ => "ogg"
        };

        return $"audio.{extension}";
    }
}
