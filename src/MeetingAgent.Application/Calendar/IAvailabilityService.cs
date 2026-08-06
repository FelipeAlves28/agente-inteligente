using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Calendar;

/// <summary>
/// Consulta a disponibilidade do implantador no Google Calendar antes de um reagendamento
/// (RF42/RF50) e busca alternativas quando o horário solicitado está ocupado (RF44).
/// Todos os horários são em horário local da operação (RF40).
/// </summary>
public interface IAvailabilityService
{
    /// <summary>
    /// Indica se o horário local solicitado está disponível: dentro do horário comercial,
    /// em dia útil e sem conflito na agenda do implantador (RF42).
    /// </summary>
    Task<bool> IsAvailableAsync(Meeting meeting, DateTime startLocal, CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca o próximo horário disponível priorizando o mesmo dia (a partir do horário
    /// solicitado) e, na ausência, os próximos dias úteis (RF44). Retorna <c>null</c> quando
    /// não há alternativa dentro da janela de busca ou o provedor não está disponível (RNF07).
    /// </summary>
    Task<DateTime?> FindAlternativeAsync(Meeting meeting, DateTime desiredStartLocal, CancellationToken cancellationToken = default);
}
