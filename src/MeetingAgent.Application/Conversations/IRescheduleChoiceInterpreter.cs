namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Interpreta qual horário proposto o cliente escolheu na resposta (RF07).
/// Retorna <c>null</c> quando não é possível identificar a escolha.
/// </summary>
public interface IRescheduleChoiceInterpreter
{
    DateTime? Interpret(string clientMessage, IReadOnlyList<DateTime> proposedSlots);
}
