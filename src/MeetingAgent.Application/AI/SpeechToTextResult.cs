namespace MeetingAgent.Application.AI;

/// <summary>
/// Situação da transcrição de um áudio (RG-AUDIO.2).
/// </summary>
public enum SpeechToTextStatus
{
    /// <summary>Texto transcrito com confiança suficiente para seguir o fluxo (RF51).</summary>
    Transcribed = 0,

    /// <summary>Transcrição vazia ou insuficiente; o agente pede repetição (RF55/RF56).</summary>
    LowConfidence = 1,

    /// <summary>Serviço indisponível ou erro técnico; o agente pede reenvio ou texto (RF60).</summary>
    Failed = 2
}

/// <summary>
/// Resultado da transcrição de um áudio (RF51/RF60). O canal não altera o comportamento do
/// agente: quando <see cref="Status"/> é <see cref="SpeechToTextStatus.Transcribed"/>, o
/// <see cref="Text"/> segue o mesmo fluxo das mensagens de texto (RG-CANAL).
/// </summary>
public sealed record SpeechToTextResult(SpeechToTextStatus Status, string Text, double Confidence)
{
    public static SpeechToTextResult Transcribed(string text, double confidence = 1d)
        => new(SpeechToTextStatus.Transcribed, text, confidence);

    public static SpeechToTextResult LowConfidence(string text = "", double confidence = 0d)
        => new(SpeechToTextStatus.LowConfidence, text, confidence);

    public static SpeechToTextResult Failed()
        => new(SpeechToTextStatus.Failed, string.Empty, 0d);
}
