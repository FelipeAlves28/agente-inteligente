using MeetingAgent.Application.Scheduling;

namespace MeetingAgent.Application.AI;

public sealed class TemplateMessageGenerator : IMessageGenerator
{
    public Task<string> GenerateConfirmationAsync(MessageGenerationContext context, CancellationToken cancellationToken = default)
    {
        var message = MeetingMessageTemplates.Confirmation(context.ContactName, context.ScheduledAtLocal);
        return Task.FromResult(message);
    }
}
