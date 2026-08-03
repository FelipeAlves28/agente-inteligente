using MeetingAgent.Domain.Meetings;
using MeetingAgent.Domain.Repositories;

namespace MeetingAgent.Tests.Calendar.Fakes;

public sealed class FakeMeetingRepository : IMeetingRepository
{
    public List<Meeting> Meetings { get; } = new();
    public int SaveChangesCallCount { get; private set; }

    public FakeMeetingRepository(params Meeting[] initialMeetings)
    {
        Meetings.AddRange(initialMeetings);
    }

    public Task<IReadOnlyList<Meeting>> ListAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Meeting>>(Meetings);

    public Task<IReadOnlyList<Meeting>> ListByImplanterAsync(string implanterUserId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Meeting>>(
            Meetings.Where(meeting => meeting.ImplanterUserId == implanterUserId).ToList());

    public Task<Meeting?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => Task.FromResult(Meetings.FirstOrDefault(meeting => meeting.Id == id));

    public Task<Meeting?> GetForUpdateAsync(int id, CancellationToken cancellationToken = default)
        => Task.FromResult(Meetings.FirstOrDefault(meeting => meeting.Id == id));

    public Task<Meeting?> GetByExternalEventIdAsync(string externalEventId, string implanterUserId, CancellationToken cancellationToken = default)
        => Task.FromResult(Meetings.FirstOrDefault(meeting =>
            meeting.ExternalCalendarEventId == externalEventId && meeting.ImplanterUserId == implanterUserId));

    public Task<Meeting?> GetActiveByClientPhoneAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeDigits(phoneNumber);

        var match = Meetings
            .Where(meeting => meeting.Status != MeetingStatus.Cancelled && meeting.Client.PhoneNumber != null)
            .OrderByDescending(meeting => meeting.ScheduledAtUtc)
            .FirstOrDefault(meeting => NormalizeDigits(meeting.Client.PhoneNumber) == normalized);

        return Task.FromResult(match);
    }

    private static string NormalizeDigits(string? value)
        => value is null ? string.Empty : new string(value.Where(char.IsDigit).ToArray());

    public Task<IReadOnlyList<Meeting>> ListPendingConfirmationAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken = default)
    {
        var from = fromUtc.UtcDateTime;
        var to = toUtc.UtcDateTime;

        var result = Meetings
            .Where(meeting =>
                meeting.Status == MeetingStatus.Scheduled &&
                meeting.ScheduledAtUtc >= from &&
                meeting.ScheduledAtUtc < to)
            .ToList();

        return Task.FromResult<IReadOnlyList<Meeting>>(result);
    }

    public Task<IReadOnlyList<Meeting>> ListDueForReminderAsync(DateTimeOffset nowUtc, DateTimeOffset windowEndUtc, CancellationToken cancellationToken = default)
    {
        var now = nowUtc.UtcDateTime;
        var windowEnd = windowEndUtc.UtcDateTime;

        var result = Meetings
            .Where(meeting =>
                meeting.Status == MeetingStatus.Confirmed &&
                !meeting.ReminderSent &&
                meeting.ScheduledAtUtc > now &&
                meeting.ScheduledAtUtc <= windowEnd)
            .ToList();

        return Task.FromResult<IReadOnlyList<Meeting>>(result);
    }

    public Task<IReadOnlyList<Meeting>> ListAwaitingResponseAsync(DateTimeOffset nowUtc, DateTimeOffset thresholdUtc, CancellationToken cancellationToken = default)
    {
        var now = nowUtc.UtcDateTime;
        var threshold = thresholdUtc.UtcDateTime;

        var result = Meetings
            .Where(meeting =>
                meeting.Status == MeetingStatus.ConfirmationSent &&
                meeting.ScheduledAtUtc > now &&
                meeting.Conversation is not null &&
                meeting.Conversation.LastInteractionAtUtc <= threshold)
            .ToList();

        return Task.FromResult<IReadOnlyList<Meeting>>(result);
    }

    public Task AddAsync(Meeting meeting, CancellationToken cancellationToken = default)
    {
        Meetings.Add(meeting);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;
        return Task.CompletedTask;
    }
}
