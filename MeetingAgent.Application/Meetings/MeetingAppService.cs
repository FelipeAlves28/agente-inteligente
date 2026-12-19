using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Meetings.Dtos;
using MeetingAgent.Application.Risk;
using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Common;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Domain.Repositories;

namespace MeetingAgent.Application.Meetings;

public sealed class MeetingAppService : IMeetingAppService
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly INoShowRiskAssessor _riskAssessor;
    private readonly IClock _clock;

    public MeetingAppService(IMeetingRepository meetingRepository, INoShowRiskAssessor riskAssessor, IClock clock)
    {
        _meetingRepository = meetingRepository;
        _riskAssessor = riskAssessor;
        _clock = clock;
    }

    public async Task<IReadOnlyList<MeetingListItemDto>> GetMeetingsAsync(
        string userId,
        bool isAdministrator,
        CancellationToken cancellationToken = default)
    {
        var meetings = isAdministrator
            ? await _meetingRepository.ListAllAsync(cancellationToken)
            : await _meetingRepository.ListByImplanterAsync(userId, cancellationToken);

        return meetings.Select(ToListItem).ToList();
    }

    private MeetingListItemDto ToListItem(Meeting meeting) => new(
        meeting.Id,
        meeting.Title,
        ResolveClientDisplayName(meeting.Client),
        meeting.ImplanterName,
        _clock.ToLocal(meeting.ScheduledAtUtc),
        meeting.Status,
        _riskAssessor.Assess(meeting).Level);

    public async Task<MeetingDetailDto> GetMeetingDetailAsync(
        int meetingId,
        string userId,
        bool isAdministrator,
        CancellationToken cancellationToken = default)
    {
        var meeting = await _meetingRepository.GetByIdAsync(meetingId, cancellationToken);

        if (meeting is null)
            throw new NotFoundException("Reunião não encontrada.");

        if (!isAdministrator && meeting.ImplanterUserId != userId)
            throw new NotFoundException("Reunião não encontrada.");

        return ToDetail(meeting);
    }

    private MeetingDetailDto ToDetail(Meeting meeting)
    {
        var messages = meeting.Conversation is null
            ? Array.Empty<ConversationMessageDto>()
            : meeting.Conversation.Messages
                .OrderBy(message => message.SentAtUtc)
                .Select(message => new ConversationMessageDto(
                    message.Direction,
                    message.Channel,
                    message.Kind,
                    message.Content,
                    _clock.ToLocal(message.SentAtUtc),
                    message.DetectedIntent,
                    message.IntentConfidence,
                    message.ActionTaken))
                .ToArray();

        var risk = _riskAssessor.Assess(meeting);

        var confirmationSent = meeting.Conversation is not null &&
            meeting.Conversation.Messages.Any(message =>
                message.Kind is MessageKind.AutomaticConfirmation or MessageKind.ManualConfirmation);

        return new MeetingDetailDto(
            meeting.Id,
            meeting.Title,
            meeting.MeetingType,
            ResolveClientDisplayName(meeting.Client),
            meeting.Client.ContactName,
            meeting.Client.CompanyName,
            meeting.Client.Email,
            meeting.Client.PhoneNumber,
            meeting.ImplanterName,
            _clock.ToLocal(meeting.ScheduledAtUtc),
            meeting.MeetingLink,
            meeting.Status,
            meeting.ConsecutiveRescheduleCount,
            risk.Level,
            risk.Score,
            risk.Reasons,
            messages,
            confirmationSent,
            meeting.ReminderSent);
    }

    private static string ResolveClientDisplayName(Client client)
    {
        if (!string.IsNullOrWhiteSpace(client.ContactName))
            return client.ContactName;

        if (!string.IsNullOrWhiteSpace(client.CompanyName))
            return client.CompanyName;

        return "Cliente não identificado";
    }
}
