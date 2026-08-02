using MeetingAgent.Application.AI;
using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Messaging;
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
    private readonly IClock _clock;
    private readonly AgentOptions _options;

    public ReminderDispatchService(
        IMeetingRepository meetingRepository,
        IRecipientInferenceService recipientInference,
        IMessageDispatcher messageDispatcher,
        IClock clock,
        IOptions<AgentOptions> options)
    {
        _meetingRepository = meetingRepository;
        _recipientInference = recipientInference;
        _messageDispatcher = messageDispatcher;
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

            var reminder = MeetingMessageTemplates.Reminder(meeting.ScheduledAtUtc, meeting.MeetingLink, meeting.ImplanterName);

            var delivery = await _messageDispatcher.SendAsync(
                new OutboundMessage(recipient.Channel, recipient.Destination ?? string.Empty, reminder.Content),
                cancellationToken);

            conversation.AddOutboundMessage(reminder.Content, actionTaken: BuildActionTaken(reminder, delivery));
            meeting.MarkReminderSent(now);
        }

        if (meetings.Count > 0)
            await _meetingRepository.SaveChangesAsync(cancellationToken);

        return meetings.Count;
    }

    private static string BuildActionTaken(ReminderMessage reminder, MessageDeliveryResult delivery)
    {
        if (!delivery.IsDelivered)
            return $"Falha no envio do lembrete: {delivery.Error}";

        return reminder.HadLink ? "Lembrete enviado" : "Lembrete enviado (sem link)";
    }
}
