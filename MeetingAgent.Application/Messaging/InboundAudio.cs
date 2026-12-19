namespace MeetingAgent.Application.Messaging;

public sealed record InboundAudio(byte[] Content, string MimeType)
{
    public bool IsEmpty => Content is null || Content.Length == 0;
}
