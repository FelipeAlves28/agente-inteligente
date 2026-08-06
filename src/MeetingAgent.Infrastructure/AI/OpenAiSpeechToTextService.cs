using MeetingAgent.Application.AI;
using Microsoft.Extensions.Logging;
using OpenAI.Audio;

namespace MeetingAgent.Infrastructure.AI;

/// <summary>
/// Transcrição de áudio por IA (RF51/RF52) usando o serviço de STT da OpenAI (Whisper),
/// orientado para Português do Brasil (RNF19). Texto vazio é tratado como baixa confiança
/// (RF55); qualquer falha recorre ao estado <see cref="SpeechToTextStatus.Failed"/> (RF60/RNF07).
/// Os bytes do áudio são processados em memória e não são persistidos (RNF20).
/// </summary>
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

            // Áudio sem fala reconhecível → baixa confiança; o agente pede repetição (RF55).
            return string.IsNullOrWhiteSpace(text)
                ? SpeechToTextResult.LowConfidence()
                : SpeechToTextResult.Transcribed(text);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Não vaza os bytes do áudio no log (RNF20); registra o erro para monitoramento (RF60/RNF19).
            _logger.LogError(exception, "Falha ao transcrever áudio (STT). Aplicando fallback de repetição (RF60).");
            return SpeechToTextResult.Failed();
        }
    }

    // A API exige um nome de arquivo com extensão coerente com o formato do áudio.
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
