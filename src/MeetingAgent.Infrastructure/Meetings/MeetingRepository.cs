using MeetingAgent.Domain.Meetings;
using MeetingAgent.Domain.Repositories;
using MeetingAgent.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MeetingAgent.Infrastructure.Meetings;

public sealed class MeetingRepository : IMeetingRepository
{
    private readonly AppDbContext _dbContext;

    public MeetingRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Meeting>> ListAllAsync(CancellationToken cancellationToken = default)
        => await _dbContext.Meetings
            .AsNoTracking()
            .Include(meeting => meeting.Client)
            .OrderBy(meeting => meeting.ScheduledAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Meeting>> ListByImplanterAsync(string implanterUserId, CancellationToken cancellationToken = default)
        => await _dbContext.Meetings
            .AsNoTracking()
            .Include(meeting => meeting.Client)
            .Where(meeting => meeting.ImplanterUserId == implanterUserId)
            .OrderBy(meeting => meeting.ScheduledAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<Meeting?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await _dbContext.Meetings
            .AsNoTracking()
            .Include(meeting => meeting.Client)
            .Include(meeting => meeting.Conversation!)
            .ThenInclude(conversation => conversation.Messages)
            .FirstOrDefaultAsync(meeting => meeting.Id == id, cancellationToken);

    public async Task<Meeting?> GetForUpdateAsync(int id, CancellationToken cancellationToken = default)
        => await _dbContext.Meetings
            .Include(meeting => meeting.Client)
            .Include(meeting => meeting.Conversation!)
            .ThenInclude(conversation => conversation.Messages)
            .FirstOrDefaultAsync(meeting => meeting.Id == id, cancellationToken);

    public async Task<Meeting?> GetByExternalEventIdAsync(string externalEventId, string implanterUserId, CancellationToken cancellationToken = default)
        => await _dbContext.Meetings
            .Include(meeting => meeting.Client)
            .FirstOrDefaultAsync(
                meeting => meeting.ExternalCalendarEventId == externalEventId && meeting.ImplanterUserId == implanterUserId,
                cancellationToken);

    public async Task<Meeting?> GetActiveByClientPhoneAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeDigits(phoneNumber);
        if (string.IsNullOrEmpty(normalized))
            return null;

        // O telefone chega em formatos diferentes do cadastrado (ex.: "5511..." no webhook
        // e "+5511..." no seed). Como o volume de reuniões ativas é pequeno, carregamos os
        // candidatos rastreados e comparamos apenas os dígitos em memória; o retorno rastreado
        // permite que o fluxo persista as mutações no mesmo DbContext.
        var candidates = await _dbContext.Meetings
            .Include(meeting => meeting.Client)
            .Include(meeting => meeting.Conversation!)
            .ThenInclude(conversation => conversation.Messages)
            .Where(meeting =>
                meeting.Status != MeetingStatus.Cancelled &&
                meeting.Client.PhoneNumber != null)
            .OrderByDescending(meeting => meeting.ScheduledAtUtc)
            .ToListAsync(cancellationToken);

        return candidates.FirstOrDefault(meeting => NormalizeDigits(meeting.Client.PhoneNumber) == normalized);
    }

    private static string NormalizeDigits(string? value)
        => value is null ? string.Empty : new string(value.Where(char.IsDigit).ToArray());

    public async Task<IReadOnlyList<Meeting>> ListPendingConfirmationAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken = default)
    {
        var from = fromUtc.UtcDateTime;
        var to = toUtc.UtcDateTime;

        return await _dbContext.Meetings
            .Include(meeting => meeting.Client)
            .Include(meeting => meeting.Conversation!)
            .ThenInclude(conversation => conversation.Messages)
            .Where(meeting =>
                meeting.Status == MeetingStatus.Scheduled &&
                meeting.ScheduledAtUtc >= from &&
                meeting.ScheduledAtUtc < to)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Meeting>> ListDueForReminderAsync(DateTimeOffset nowUtc, DateTimeOffset windowEndUtc, CancellationToken cancellationToken = default)
    {
        var now = nowUtc.UtcDateTime;
        var windowEnd = windowEndUtc.UtcDateTime;

        return await _dbContext.Meetings
            .Include(meeting => meeting.Client)
            .Include(meeting => meeting.Conversation!)
            .ThenInclude(conversation => conversation.Messages)
            .Where(meeting =>
                meeting.Status == MeetingStatus.Confirmed &&
                !meeting.ReminderSent &&
                meeting.ScheduledAtUtc > now &&
                meeting.ScheduledAtUtc <= windowEnd)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Meeting>> ListAwaitingResponseAsync(DateTimeOffset nowUtc, DateTimeOffset thresholdUtc, CancellationToken cancellationToken = default)
    {
        var now = nowUtc.UtcDateTime;
        var threshold = thresholdUtc.UtcDateTime;

        return await _dbContext.Meetings
            .Include(meeting => meeting.Client)
            .Include(meeting => meeting.Conversation!)
            .ThenInclude(conversation => conversation.Messages)
            .Where(meeting =>
                meeting.Status == MeetingStatus.ConfirmationSent &&
                meeting.ScheduledAtUtc > now &&
                meeting.Conversation != null &&
                meeting.Conversation.LastInteractionAtUtc <= threshold)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Meeting meeting, CancellationToken cancellationToken = default)
        => await _dbContext.Meetings.AddAsync(meeting, cancellationToken);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => await _dbContext.SaveChangesAsync(cancellationToken);
}
