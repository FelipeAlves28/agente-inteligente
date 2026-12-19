namespace MeetingAgent.Domain.Conversations;

public sealed class Message
{
    public int Id { get; private set; }
    public int ConversationId { get; private set; }
    public MessageDirection Direction { get; private set; }
    public MessageChannel Channel { get; private set; }
    public MessageKind Kind { get; private set; }
    public string Content { get; private set; } = string.Empty;
    public DateTime SentAtUtc { get; private set; }
    public IntentType? DetectedIntent { get; private set; }
    public double? IntentConfidence { get; private set; }
    public string? ActionTaken { get; private set; }

    private Message()
    {
    }

    private Message(
        MessageDirection direction,
        MessageChannel channel,
        MessageKind kind,
        string content,
        IntentType? detectedIntent,
        double? intentConfidence,
        string? actionTaken)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("O conteúdo da mensagem é obrigatório.", nameof(content));

        Direction = direction;
        Channel = channel;
        Kind = kind;
        Content = content;
        DetectedIntent = detectedIntent;
        IntentConfidence = intentConfidence;
        ActionTaken = actionTaken;
        SentAtUtc = DateTime.UtcNow;
    }

    public static Message Outbound(MessageChannel channel, string content, string? actionTaken = null, MessageKind kind = MessageKind.AgentReply)
        => new(MessageDirection.Outbound, channel, kind, content, null, null, actionTaken);

    public static Message Inbound(MessageChannel channel, string content, IntentType? detectedIntent = null, double? intentConfidence = null, MessageKind kind = MessageKind.ClientReply)
        => new(MessageDirection.Inbound, channel, kind, content, detectedIntent, intentConfidence, null);
}
