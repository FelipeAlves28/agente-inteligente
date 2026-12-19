namespace MeetingAgent.Application.AI;

public enum SpeechToTextStatus
{
    Transcribed = 0,

    LowConfidence = 1,

    Failed = 2
}

public sealed record SpeechToTextResult(SpeechToTextStatus Status, string Text, double Confidence)
{
    public static SpeechToTextResult Transcribed(string text, double confidence = 1d)
        => new(SpeechToTextStatus.Transcribed, text, confidence);

    public static SpeechToTextResult LowConfidence(string text = "", double confidence = 0d)
        => new(SpeechToTextStatus.LowConfidence, text, confidence);

    public static SpeechToTextResult Failed()
        => new(SpeechToTextStatus.Failed, string.Empty, 0d);
}
