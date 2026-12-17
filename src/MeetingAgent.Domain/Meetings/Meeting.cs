using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Common;
using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Domain.Meetings;

public sealed class Meeting
{
    private List<DateTime> _proposedRescheduleSlots = new();

    public int Id { get; private set; }
    public string ImplanterUserId { get; private set; } = string.Empty;
    public string ImplanterName { get; private set; } = string.Empty;
    public int ClientId { get; private set; }
    public Client Client { get; private set; } = null!;
    public string Title { get; private set; } = string.Empty;
    public string? MeetingType { get; private set; }
    public string? Description { get; private set; }
    public MeetingContext? Context { get; private set; }
    public DateTime ScheduledAtUtc { get; private set; }
    public string? MeetingLink { get; private set; }
    public MeetingStatus Status { get; private set; }
    public int ConsecutiveRescheduleCount { get; private set; }
    public string? ExternalCalendarEventId { get; private set; }
    public bool ReminderSent { get; private set; }
    public DateTime? ReminderSentAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public Conversation? Conversation { get; private set; }

    public IReadOnlyList<DateTime> ProposedRescheduleSlots => _proposedRescheduleSlots.AsReadOnly();

    private Meeting()
    {
    }

    public Meeting(
        string implanterUserId,
        string implanterName,
        Client client,
        string title,
        DateTime scheduledAtUtc,
        string? meetingType = null,
        string? meetingLink = null,
        string? externalCalendarEventId = null,
        string? description = null,
        MeetingContext? context = null)
    {
        if (string.IsNullOrWhiteSpace(implanterUserId))
            throw new ArgumentException("O implantador é obrigatório.", nameof(implanterUserId));

        if (client is null)
            throw new ArgumentNullException(nameof(client));

        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("O título da reunião é obrigatório.", nameof(title));

        ImplanterUserId = implanterUserId;
        ImplanterName = implanterName;
        Client = client;
        Title = title;
        ScheduledAtUtc = scheduledAtUtc;
        MeetingType = meetingType;
        MeetingLink = meetingLink;
        ExternalCalendarEventId = externalCalendarEventId;
        Description = description;
        Context = context;
        Status = MeetingStatus.Scheduled;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public Conversation StartConversation(MessageChannel channel)
    {
        Conversation ??= new Conversation(channel);
        return Conversation;
    }

    public void UpdateFromCalendar(
        string title,
        DateTime scheduledAtUtc,
        string? meetingLink,
        string? meetingType = null,
        string? description = null,
        MeetingContext? context = null)
    {
        EnsureNotCancelled();

        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("O título da reunião é obrigatório.", nameof(title));

        Title = title;
        ScheduledAtUtc = scheduledAtUtc;
        MeetingLink = meetingLink;
        Description = description;
        Context = context;

        if (!string.IsNullOrWhiteSpace(meetingType))
            MeetingType = meetingType;
    }

    public void MarkConfirmationSent()
    {
        EnsureNotCancelled();
        Status = MeetingStatus.ConfirmationSent;
    }

    public void Confirm()
    {
        EnsureNotCancelled();
        Status = MeetingStatus.Confirmed;
    }

    public bool CanRescheduleAutomatically(int maxConsecutiveReschedules)
        => ConsecutiveRescheduleCount < maxConsecutiveReschedules;

    public void RequestReschedule(IReadOnlyList<DateTime> proposedSlots)
    {
        EnsureNotCancelled();

        if (proposedSlots is null || proposedSlots.Count == 0)
            throw new DomainException("É necessário propor ao menos um horário para reagendamento.");

        _proposedRescheduleSlots = proposedSlots.ToList();
        Status = MeetingStatus.RescheduleRequested;
    }

    public void ConfirmReschedule(DateTime newScheduledAtUtc, DateTime? newEndUtc = null)
    {
        EnsureNotCancelled();

        ScheduledAtUtc = newScheduledAtUtc;

        if (newEndUtc.HasValue && Context is not null)
            Context = new MeetingContext(
                Context.RepresentativeName,
                Context.Observations,
                Context.AdditionalNotes,
                newEndUtc.Value);

        ConsecutiveRescheduleCount++;
        Status = MeetingStatus.Rescheduled;
        _proposedRescheduleSlots = new List<DateTime>();
    }

    public void MarkNoResponse()
    {
        EnsureNotCancelled();
        Status = MeetingStatus.NoResponse;
    }

    public void MarkReminderSent(DateTime sentAtUtc)
    {
        ReminderSent = true;
        ReminderSentAtUtc = sentAtUtc;
    }

    public void EscalateToHuman()
    {
        EnsureNotCancelled();
        Status = MeetingStatus.AwaitingHuman;
    }

    public void Cancel()
    {
        EnsureNotCancelled();
        Status = MeetingStatus.Cancelled;
    }

    private void EnsureNotCancelled()
    {
        if (Status == MeetingStatus.Cancelled)
            throw new DomainException("A reunião está cancelada e não pode ser alterada.");
    }
}
