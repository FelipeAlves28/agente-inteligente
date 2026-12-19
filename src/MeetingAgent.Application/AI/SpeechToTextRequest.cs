namespace MeetingAgent.Application.AI;

public sealed record SpeechToTextRequest(byte[] Audio, string MimeType, string Language = "pt")
{
    public bool IsEmpty => Audio is null || Audio.Length == 0;
}
