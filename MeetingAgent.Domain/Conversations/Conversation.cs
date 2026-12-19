namespace MeetingAgent.Domain.Conversations;

public sealed class Conversation
{
    private readonly List<Message> _messages = new();

    public int Id { get; private set; }
    public int MeetingId { get; private set; }
    public MessageChannel Channel { get; private set; }
    public DateTime StartedAtUtc { get; private set; }
    public DateTime LastInteractionAtUtc { get; private set; }

    public IReadOnlyCollection<Message> Messages => _messages.AsReadOnly();

    private Conversation()
    {
    }

    public Conversation(MessageChannel channel)
    {
        Channel = channel;
        StartedAtUtc = DateTime.UtcNow;
        LastInteractionAtUtc = StartedAtUtc;
    }

    public Message AddOutboundMessage(string content, string? actionTaken = null, MessageKind kind = MessageKind.AgentReply)
    {
        var message = Message.Outbound(Channel, content, actionTaken, kind);
        Append(message);
        return message;
    }

    public Message AddInboundMessage(string content, IntentType? detectedIntent = null, double? intentConfidence = null, MessageKind kind = MessageKind.ClientReply)
    {
        var message = Message.Inbound(Channel, content, detectedIntent, intentConfidence, kind);
        Append(message);
        return message;
    }

    private void Append(Message message)
    {
        _messages.Add(message);
        LastInteractionAtUtc = message.SentAtUtc;
    }
}
