namespace MeetingAgent.Application.AI;

/// <summary>
/// Áudio a transcrever (RF51). <see cref="Audio"/> traz os bytes do arquivo recebido do
/// cliente; <see cref="Language"/> orienta a transcrição para o idioma esperado (pt-BR por
/// padrão — RF52/RNF19). Os bytes são processados em memória e não são persistidos (RNF20).
/// </summary>
public sealed record SpeechToTextRequest(byte[] Audio, string MimeType, string Language = "pt")
{
    public bool IsEmpty => Audio is null || Audio.Length == 0;
}
