namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Extrai a data/horário que o cliente informou ao pedir reagendamento (RF41).
/// A resolução de termos relativos ("hoje", "amanhã", dias da semana) usa o
/// horário local da operação (RF40).
/// </summary>
public interface IRescheduleRequestParser
{
    RescheduleRequest Parse(string message, DateTime nowLocal);
}
