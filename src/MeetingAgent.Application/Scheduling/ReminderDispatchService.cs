using MeetingAgent.Application.AI;
using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Calendar;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Domain.Repositories;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Application.Scheduling;

/// <summary>
/// Envia o lembrete de 30 minutos antes das reuniões confirmadas (RF14/RNF14).
/// </summary>
public sealed class ReminderDispatchService : IReminderDispatchService
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly IRecipientInferenceService _recipientInference;
    private readonly IMessageDispatcher _messageDispatcher;
    private readonly IMeetingCalendarRefresher _calendarRefresher;
    private readonly IClock _clock;
    private readonly AgentOptions _options;

    public ReminderDispatchService(
        IMeetingRepository meetingRepository,
        IRecipientInferenceService recipientInference,
        IMessageDispatcher messageDispatcher,
        IMeetingCalendarRefresher calendarRefresher,
        IClock clock,
        IOptions<AgentOptions> options)
    {
        _meetingRepository = meetingRepository;
        _recipientInference = recipientInference;
        _messageDispatcher = messageDispatcher;
        _calendarRefresher = calendarRefresher;
        _clock = clock;
        _options = options.Value;
    }

    public async Task<int> DispatchDueRemindersAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var windowEnd = now.AddMinutes(_options.ReminderMinutesBefore);

        var meetings = await _meetingRepository.ListDueForReminderAsync(now, windowEnd, cancellationToken);

        foreach (var meeting in meetings)
        {
            var recipient = _recipientInference.Resolve(meeting.Client);
            var conversation = meeting.StartConversation(recipient.Channel);

            var reminder = MeetingMessageTemplates.Reminder(_clock.ToLocal(meeting.ScheduledAtUtc), meeting.MeetingLink, meeting.ImplanterName);

            var delivery = await _messageDispatcher.SendAsync(
                new OutboundMessage(recipient.Channel, recipient.Destination ?? string.Empty, reminder.Content),
                cancellationToken);

            conversation.AddOutboundMessage(reminder.Content, actionTaken: BuildActionTaken(reminder, delivery), kind: MessageKind.Reminder);
            meeting.MarkReminderSent(now);
        }

        if (meetings.Count > 0)
            await _meetingRepository.SaveChangesAsync(cancellationToken);

        return meetings.Count;
    }

    public async Task<ManualDispatchResult> DispatchReminderForMeetingAsync(int meetingId, CancellationToken cancellationToken = default)
    {
        var meeting = await _meetingRepository.GetForUpdateAsync(meetingId, cancellationToken);
        if (meeting is null)
            return ManualDispatchResult.Failure("Reunião não encontrada.");

        if (meeting.Status == MeetingStatus.Cancelled)
            return ManualDispatchResult.Failure("A reunião está cancelada e não pode receber lembrete.");

        // RF37: usa os dados mais recentes do Calendar antes de gerar o lembrete.
        await _calendarRefresher.RefreshAsync(meeting, cancellationToken);

        var recipient = _recipientInference.Resolve(meeting.Client);
        var conversation = meeting.StartConversation(recipient.Channel);

        var reminder = MeetingMessageTemplates.Reminder(_clock.ToLocal(meeting.ScheduledAtUtc), meeting.MeetingLink, meeting.ImplanterName);

        var delivery = await _messageDispatcher.SendAsync(
            new OutboundMessage(conversation.Channel, recipient.Destination ?? string.Empty, reminder.Content),
            cancellationToken);

        conversation.AddOutboundMessage(reminder.Content, actionTaken: BuildActionTaken(reminder, delivery), kind: MessageKind.Reminder);
        meeting.MarkReminderSent(_clock.UtcNow);

        await _meetingRepository.SaveChangesAsync(cancellationToken);

        return delivery.IsDelivered
            ? ManualDispatchResult.Success("Lembrete enviado.")
            : ManualDispatchResult.Failure(delivery.Error ?? "Falha no envio do lembrete.");
    }

    private static string BuildActionTaken(ReminderMessage reminder, MessageDeliveryResult delivery)
    {
        if (!delivery.IsDelivered)
            return $"Falha no envio do lembrete: {delivery.Error}";

        return reminder.HadLink ? "Lembrete enviado" : "Lembrete enviado (sem link)";
    }
}
