using MeetingAgent.Application.Conversations;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Tests.Webhooks.Fakes;

public sealed class RecordingConversationFlowService : IConversationFlowService
{
    public List<(string From, string Message)> TextReplies { get; } = new();

    public List<(string From, InboundAudio Audio)> AudioReplies { get; } = new();

    public bool ThrowOnProcess { get; init; }

    public Task<ConversationFlowResult?> ProcessInboundReplyAsync(
        MessageChannel channel, string senderAddress, string message, CancellationToken cancellationToken = default)
    {
        if (ThrowOnProcess)
            throw new InvalidOperationException("falha simulada");

        TextReplies.Add((senderAddress, message));
        return Task.FromResult<ConversationFlowResult?>(null);
    }

    public Task<ConversationFlowResult?> ProcessInboundAudioReplyAsync(
        MessageChannel channel, string senderAddress, InboundAudio audio, CancellationToken cancellationToken = default)
    {
        AudioReplies.Add((senderAddress, audio));
        return Task.FromResult<ConversationFlowResult?>(null);
    }
}
