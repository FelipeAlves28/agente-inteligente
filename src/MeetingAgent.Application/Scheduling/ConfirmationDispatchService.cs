using MeetingAgent.Application.AI;
using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Repositories;

namespace MeetingAgent.Application.Scheduling;

/// <summary>
/// Dispara a mensagem de confirmação para as reuniões do dia seguinte (RF02).
/// A mensagem é gerada por IA (RF03) com fallback por template (RNF07), o
/// destinatário/canal é inferido pelas regras de contato (RF03.1) e a entrega
/// é feita pelo canal correspondente.
/// </summary>
public sealed class ConfirmationDispatchService : IConfirmationDispatchService
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly IMessageGenerator _messageGenerator;
    private readonly IRecipientInferenceService _recipientInference;
    private readonly IMessageDispatcher _messageDispatcher;
    private readonly IClock _clock;

    public ConfirmationDispatchService(
        IMeetingRepository meetingRepository,
        IMessageGenerator messageGenerator,
        IRecipientInferenceService recipientInference,
        IMessageDispatcher messageDispatcher,
        IClock clock)
    {
        _meetingRepository = meetingRepository;
        _messageGenerator = messageGenerator;
        _recipientInference = recipientInference;
        _messageDispatcher = messageDispatcher;
        _clock = clock;
    }

    public async Task<int> DispatchForTomorrowAsync(CancellationToken cancellationToken = default)
    {
        var (fromUtc, toUtc) = GetTomorrowWindowUtc();
        var meetings = await _meetingRepository.ListPendingConfirmationAsync(fromUtc, toUtc, cancellationToken);

        foreach (var meeting in meetings)
        {
            var recipient = _recipientInference.Resolve(meeting.Client);
            var conversation = meeting.StartConversation(recipient.Channel);

            var context = new MessageGenerationContext(
                meeting.Client.ContactName,
                meeting.Client.CompanyName,
                meeting.ImplanterName,
                meeting.ScheduledAtUtc,
                meeting.MeetingType,
                meeting.MeetingLink,
                meeting.Context?.RepresentativeName,
                meeting.Context?.Observations);

            var content = await _messageGenerator.GenerateConfirmationAsync(context, cancellationToken);

            var delivery = await _messageDispatcher.SendAsync(
                new OutboundMessage(recipient.Channel, recipient.Destination ?? string.Empty, content),
                cancellationToken);

            conversation.AddOutboundMessage(
                content,
                actionTaken: delivery.IsDelivered
                    ? "Confirmação enviada"
                    : $"Falha no envio da confirmação: {delivery.Error}");

            meeting.MarkConfirmationSent();
        }

        if (meetings.Count > 0)
            await _meetingRepository.SaveChangesAsync(cancellationToken);

        return meetings.Count;
    }

    private (DateTimeOffset FromUtc, DateTimeOffset ToUtc) GetTomorrowWindowUtc()
    {
        var tomorrow = _clock.UtcNow.Date.AddDays(1);
        var fromUtc = new DateTimeOffset(tomorrow, TimeSpan.Zero);
        return (fromUtc, fromUtc.AddDays(1));
    }
}
