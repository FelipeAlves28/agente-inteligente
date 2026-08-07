using MeetingAgent.Application.AI;
using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Calendar;
using MeetingAgent.Application.Common.Time;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Meetings;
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
    private readonly IMeetingCalendarRefresher _calendarRefresher;
    private readonly IClock _clock;
    private readonly IBusinessCalendar _businessCalendar;

    public ConfirmationDispatchService(
        IMeetingRepository meetingRepository,
        IMessageGenerator messageGenerator,
        IRecipientInferenceService recipientInference,
        IMessageDispatcher messageDispatcher,
        IMeetingCalendarRefresher calendarRefresher,
        IClock clock,
        IBusinessCalendar businessCalendar)
    {
        _meetingRepository = meetingRepository;
        _messageGenerator = messageGenerator;
        _recipientInference = recipientInference;
        _messageDispatcher = messageDispatcher;
        _calendarRefresher = calendarRefresher;
        _clock = clock;
        _businessCalendar = businessCalendar;
    }

    // RF72/RF73/RF75: na sexta busca a segunda; nos demais dias úteis, o próximo dia útil.
    public async Task<int> DispatchForNextBusinessDayAsync(CancellationToken cancellationToken = default)
    {
        var (fromUtc, toUtc) = GetNextBusinessDayWindowUtc();
        var meetings = await _meetingRepository.ListPendingConfirmationAsync(fromUtc, toUtc, cancellationToken);

        foreach (var meeting in meetings)
            await SendConfirmationAsync(meeting, MessageKind.AutomaticConfirmation, "Confirmação enviada", cancellationToken);

        if (meetings.Count > 0)
            await _meetingRepository.SaveChangesAsync(cancellationToken);

        return meetings.Count;
    }

    public async Task<ManualDispatchResult> DispatchForMeetingAsync(int meetingId, CancellationToken cancellationToken = default)
    {
        var meeting = await _meetingRepository.GetForUpdateAsync(meetingId, cancellationToken);
        if (meeting is null)
            return ManualDispatchResult.Failure("Reunião não encontrada.");

        if (meeting.Status == MeetingStatus.Cancelled)
            return ManualDispatchResult.Failure("A reunião está cancelada e não pode receber confirmação.");

        // RF37: usa os dados mais recentes do Calendar antes de gerar a mensagem.
        await _calendarRefresher.RefreshAsync(meeting, cancellationToken);

        var delivery = await SendConfirmationAsync(
            meeting,
            MessageKind.ManualConfirmation,
            "Confirmação enviada manualmente pelo administrador",
            cancellationToken);

        await _meetingRepository.SaveChangesAsync(cancellationToken);

        return delivery.IsDelivered
            ? ManualDispatchResult.Success("Confirmação enviada.")
            : ManualDispatchResult.Failure(delivery.Error ?? "Falha no envio da confirmação.");
    }

    private async Task<MessageDeliveryResult> SendConfirmationAsync(
        Meeting meeting,
        MessageKind kind,
        string successAction,
        CancellationToken cancellationToken)
    {
        var recipient = _recipientInference.Resolve(meeting.Client);
        var conversation = meeting.StartConversation(recipient.Channel);

        var context = new MessageGenerationContext(
            meeting.Client.ContactName,
            meeting.Client.CompanyName,
            meeting.ImplanterName,
            _clock.ToLocal(meeting.ScheduledAtUtc),
            meeting.MeetingType,
            meeting.MeetingLink,
            meeting.Context?.RepresentativeName,
            meeting.Context?.Observations);

        var content = await _messageGenerator.GenerateConfirmationAsync(context, cancellationToken);

        var delivery = await _messageDispatcher.SendAsync(
            new OutboundMessage(conversation.Channel, recipient.Destination ?? string.Empty, content),
            cancellationToken);

        conversation.AddOutboundMessage(
            content,
            actionTaken: delivery.IsDelivered ? successAction : $"Falha no envio da confirmação: {delivery.Error}",
            kind: kind);

        meeting.MarkConfirmationSent();
        return delivery;
    }

    // Janela calculada no horário local (RNF21): sexta → segunda, demais dias úteis → dia seguinte (RF74/RG-EXP.2).
    // Convertida para UTC para a consulta na base (RG-TZ.1).
    private (DateTimeOffset FromUtc, DateTimeOffset ToUtc) GetNextBusinessDayWindowUtc()
    {
        var todayLocal = DateOnly.FromDateTime(_clock.LocalNow);
        var targetLocal = _businessCalendar.NextBusinessDay(todayLocal);
        var fromLocal = targetLocal.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var fromUtc = new DateTimeOffset(_clock.ToUtc(fromLocal), TimeSpan.Zero);
        return (fromUtc, fromUtc.AddDays(1));
    }
}
