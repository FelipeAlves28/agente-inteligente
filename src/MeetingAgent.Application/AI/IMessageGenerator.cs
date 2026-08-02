namespace MeetingAgent.Application.AI;

/// <summary>
/// Gera a mensagem de confirmação enviada ao cliente (RF03).
/// A implementação real usa IA; havendo indisponibilidade, aplica-se o
/// fallback por template (RNF07).
/// </summary>
public interface IMessageGenerator
{
    Task<string> GenerateConfirmationAsync(MessageGenerationContext context, CancellationToken cancellationToken = default);
}
