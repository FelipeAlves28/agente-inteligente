namespace MeetingAgent.Application.AI;

public interface IMessageGenerator
{
    Task<string> GenerateConfirmationAsync(MessageGenerationContext context, CancellationToken cancellationToken = default);
}
