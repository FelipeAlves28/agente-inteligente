using MeetingAgent.Application.Scheduling;

namespace MeetingAgent.Application.AI;

/// <summary>
/// Geração de mensagem por template (RNF07), usada como fallback quando a IA
/// não está configurada ou indisponível.
/// </summary>
public sealed class TemplateMessageGenerator : IMessageGenerator
{
    public Task<string> GenerateConfirmationAsync(MessageGenerationContext context, CancellationToken cancellationToken = default)
    {
        var message = MeetingMessageTemplates.Confirmation(context.ContactName, context.ScheduledAtLocal);
        return Task.FromResult(message);
    }
}
