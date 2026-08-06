using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Domain.Repositories;

public interface IMeetingRepository
{
    Task<IReadOnlyList<Meeting>> ListAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Meeting>> ListByImplanterAsync(string implanterUserId, CancellationToken cancellationToken = default);

    Task<Meeting?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Carrega a reunião rastreada (para escrita), com cliente e conversa incluídos.</summary>
    Task<Meeting?> GetForUpdateAsync(int id, CancellationToken cancellationToken = default);

    Task<Meeting?> GetByExternalEventIdAsync(string externalEventId, string implanterUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Localiza a reunião ativa mais recente de um cliente pelo telefone, usada para
    /// rotear respostas recebidas por webhook (o webhook entrega o telefone, não o id).
    /// </summary>
    Task<Meeting?> GetActiveByClientPhoneAsync(string phoneNumber, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Meeting>> ListPendingConfirmationAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Meeting>> ListDueForReminderAsync(DateTimeOffset nowUtc, DateTimeOffset windowEndUtc, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Meeting>> ListAwaitingResponseAsync(DateTimeOffset nowUtc, DateTimeOffset thresholdUtc, CancellationToken cancellationToken = default);

    Task AddAsync(Meeting meeting, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
