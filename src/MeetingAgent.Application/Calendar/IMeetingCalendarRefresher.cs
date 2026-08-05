using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Calendar;

/// <summary>
/// Atualiza uma reunião com os dados mais recentes do evento no Google Calendar (RF37),
/// antes de gerar uma mensagem ou responder perguntas. A reunião é mutada em memória; a
/// persistência fica a cargo de quem chama. Falhas ou indisponibilidade não interrompem o
/// fluxo (RNF07).
/// </summary>
public interface IMeetingCalendarRefresher
{
    /// <summary>
    /// Relê o evento vinculado à reunião e atualiza título, horário, link, descrição e contexto.
    /// Retorna <c>true</c> quando houve atualização a partir do Calendar.
    /// </summary>
    Task<bool> RefreshAsync(Meeting meeting, CancellationToken cancellationToken = default);
}
