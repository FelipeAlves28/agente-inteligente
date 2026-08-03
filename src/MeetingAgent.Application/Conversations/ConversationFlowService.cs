using MeetingAgent.Application.AI;
using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Application.Notifications;
using MeetingAgent.Domain.Auditing;
using MeetingAgent.Domain.Common;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Domain.Notifications;
using MeetingAgent.Domain.Repositories;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Orquestra o fluxo de conversa: classifica a intenção (RF05), aplica a ação de
/// negócio (confirmar/reagendar/cancelar), respeita o limite de reagendamentos
/// (RF09), responde pelo canal (RF06) e audita cada decisão.
/// </summary>
public sealed class ConversationFlowService : IConversationFlowService
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly IIntentClassifier _intentClassifier;
    private readonly IRecipientInferenceService _recipientInference;
    private readonly IMessageDispatcher _messageDispatcher;
    private readonly ISlotSuggestionService _slotSuggestion;
    private readonly IRescheduleChoiceInterpreter _choiceInterpreter;
    private readonly IMeetingQuestionResponder _questionResponder;
    private readonly IAuditService _auditService;
    private readonly INotificationService _notificationService;
    private readonly AgentOptions _options;

    public ConversationFlowService(
        IMeetingRepository meetingRepository,
        IIntentClassifier intentClassifier,
        IRecipientInferenceService recipientInference,
        IMessageDispatcher messageDispatcher,
        ISlotSuggestionService slotSuggestion,
        IRescheduleChoiceInterpreter choiceInterpreter,
        IMeetingQuestionResponder questionResponder,
        IAuditService auditService,
        INotificationService notificationService,
        IOptions<AgentOptions> options)
    {
        _meetingRepository = meetingRepository;
        _intentClassifier = intentClassifier;
        _recipientInference = recipientInference;
        _messageDispatcher = messageDispatcher;
        _slotSuggestion = slotSuggestion;
        _choiceInterpreter = choiceInterpreter;
        _questionResponder = questionResponder;
        _auditService = auditService;
        _notificationService = notificationService;
        _options = options.Value;
    }

    public async Task<ConversationFlowResult> ProcessClientReplyAsync(
        int meetingId,
        string clientMessage,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(clientMessage))
            throw new DomainException("A mensagem do cliente é obrigatória.");

        var meeting = await _meetingRepository.GetForUpdateAsync(meetingId, cancellationToken)
            ?? throw new NotFoundException("Reunião não encontrada.");

        return await ProcessAsync(meeting, clientMessage, cancellationToken);
    }

    public async Task<ConversationFlowResult?> ProcessInboundReplyAsync(
        MessageChannel channel,
        string senderAddress,
        string message,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(senderAddress) || string.IsNullOrWhiteSpace(message))
            return null;

        // O único webhook de entrada suportado hoje é o do WhatsApp, cuja resolução é por telefone.
        if (channel != MessageChannel.WhatsApp)
            return null;

        var meeting = await _meetingRepository.GetActiveByClientPhoneAsync(senderAddress, cancellationToken);
        if (meeting is null)
            return null;

        return await ProcessAsync(meeting, message, cancellationToken);
    }

    private async Task<ConversationFlowResult> ProcessAsync(
        Meeting meeting,
        string clientMessage,
        CancellationToken cancellationToken)
    {
        var recipient = _recipientInference.Resolve(meeting.Client);
        var conversation = meeting.Conversation ?? meeting.StartConversation(recipient.Channel);

        var intent = await _intentClassifier.ClassifyAsync(new IntentClassificationRequest(clientMessage), cancellationToken);
        conversation.AddInboundMessage(clientMessage, intent.Intent, intent.Confidence);

        var outcome = await HandleAsync(meeting, intent.Intent, clientMessage, cancellationToken);

        var delivery = await _messageDispatcher.SendAsync(
            new OutboundMessage(conversation.Channel, recipient.Destination ?? string.Empty, outcome.Reply),
            cancellationToken);

        conversation.AddOutboundMessage(outcome.Reply, BuildActionTaken(outcome.ActionSummary, delivery), outcome.Kind);

        await NotifyImplanterIfNeededAsync(meeting, outcome, cancellationToken);

        await _auditService.RecordAsync(outcome.AuditAction, $"Reunião {meeting.Id}: {outcome.ActionSummary}", cancellationToken);
        await _meetingRepository.SaveChangesAsync(cancellationToken);

        return new ConversationFlowResult(intent.Intent, meeting.Status, outcome.Reply);
    }

    private async Task NotifyImplanterIfNeededAsync(Meeting meeting, FlowOutcome outcome, CancellationToken cancellationToken)
    {
        NotificationReason? reason = outcome.AuditAction switch
        {
            AuditActions.ConversationEscalated => NotificationReason.EscalatedToHuman,
            AuditActions.ConversationCancelled => NotificationReason.ClientCancelled,
            _ => null
        };

        if (reason is null)
            return;

        await _notificationService.NotifyImplanterAsync(
            meeting.Id,
            meeting.ImplanterUserId,
            reason.Value,
            outcome.ActionSummary,
            cancellationToken);
    }

    private async Task<FlowOutcome> HandleAsync(
        Meeting meeting,
        IntentType intent,
        string clientMessage,
        CancellationToken cancellationToken)
    {
        if (meeting.Status == MeetingStatus.Cancelled)
            return new FlowOutcome(
                ConversationReplyTemplates.CancellationAck(meeting.Client.ContactName),
                "Reunião já estava cancelada",
                AuditActions.ConversationReplied);

        // Saudação e pergunta são informativas: consultam o contexto e não alteram o estado (RG-SAUD.1).
        if (intent == IntentType.Greeting)
            return new FlowOutcome(
                ConversationReplyTemplates.GreetingAck(meeting.Client.ContactName),
                "Cliente cumprimentou",
                AuditActions.ConversationReplied);

        if (intent == IntentType.Question)
            return await AnswerQuestionAsync(meeting, clientMessage, cancellationToken);

        if (meeting.Status == MeetingStatus.RescheduleRequested)
            return HandleRescheduleChoice(meeting, intent, clientMessage);

        return intent switch
        {
            IntentType.Confirm => Confirm(meeting),
            IntentType.Cancel => Cancel(meeting),
            IntentType.Reschedule => StartReschedule(meeting),
            IntentType.DelayNotice => new FlowOutcome(
                ConversationReplyTemplates.DelayAck(),
                "Cliente avisou atraso",
                AuditActions.ConversationReplied),
            _ => new FlowOutcome(
                ConversationReplyTemplates.ClarificationRequest(),
                "Mensagem não compreendida",
                AuditActions.ConversationReplied)
        };
    }

    private async Task<FlowOutcome> AnswerQuestionAsync(Meeting meeting, string clientMessage, CancellationToken cancellationToken)
    {
        var context = new MeetingQuestionContext(
            clientMessage,
            meeting.Client.ContactName,
            meeting.Client.CompanyName,
            meeting.Context?.RepresentativeName,
            meeting.ImplanterName,
            meeting.ScheduledAtUtc,
            meeting.Context?.EndUtc,
            meeting.MeetingType,
            meeting.MeetingLink,
            meeting.Context?.Observations);

        var reply = await _questionResponder.AnswerAsync(context, cancellationToken);
        return new FlowOutcome(reply, "Dúvida do cliente respondida", AuditActions.ConversationReplied);
    }

    private FlowOutcome HandleRescheduleChoice(Meeting meeting, IntentType intent, string clientMessage)
    {
        if (intent == IntentType.Cancel)
            return Cancel(meeting);

        if (intent == IntentType.Reschedule)
            return StartReschedule(meeting);

        var chosen = _choiceInterpreter.Interpret(clientMessage, meeting.ProposedRescheduleSlots);

        if (chosen is null && intent == IntentType.Confirm && meeting.ProposedRescheduleSlots.Count > 0)
            chosen = meeting.ProposedRescheduleSlots[0];

        if (chosen is null)
            return new FlowOutcome(
                ConversationReplyTemplates.RescheduleProposal(meeting.ProposedRescheduleSlots),
                "Aguardando escolha de horário",
                AuditActions.ConversationRescheduleRequested,
                MessageKind.Reschedule);

        meeting.ConfirmReschedule(chosen.Value);
        return new FlowOutcome(
            ConversationReplyTemplates.RescheduleConfirmed(chosen.Value),
            $"Reagendado para {chosen.Value:dd/MM HH:mm}",
            AuditActions.ConversationRescheduled,
            MessageKind.Reschedule);
    }

    private FlowOutcome StartReschedule(Meeting meeting)
    {
        if (!meeting.CanRescheduleAutomatically(_options.MaxConsecutiveReschedules))
            return Escalate(meeting);

        var slots = _slotSuggestion.SuggestNextSlots(meeting.ScheduledAtUtc, _options.SuggestedSlotsCount);
        meeting.RequestReschedule(slots);

        return new FlowOutcome(
            ConversationReplyTemplates.RescheduleProposal(slots),
            "Horários propostos para reagendamento",
            AuditActions.ConversationRescheduleRequested,
            MessageKind.Reschedule);
    }

    private static FlowOutcome Confirm(Meeting meeting)
    {
        meeting.Confirm();
        return new FlowOutcome(
            ConversationReplyTemplates.ConfirmationAck(meeting.Client.ContactName),
            "Cliente confirmou presença",
            AuditActions.ConversationConfirmed);
    }

    private static FlowOutcome Cancel(Meeting meeting)
    {
        meeting.Cancel();
        return new FlowOutcome(
            ConversationReplyTemplates.CancellationAck(meeting.Client.ContactName),
            "Cliente cancelou a reunião",
            AuditActions.ConversationCancelled);
    }

    private static FlowOutcome Escalate(Meeting meeting)
    {
        meeting.EscalateToHuman();
        return new FlowOutcome(
            ConversationReplyTemplates.RescheduleLimitReached(),
            "Limite de reagendamentos atingido; escalado para atendente",
            AuditActions.ConversationEscalated);
    }

    private static string BuildActionTaken(string actionSummary, MessageDeliveryResult delivery)
        => delivery.IsDelivered ? actionSummary : $"{actionSummary} (falha no envio: {delivery.Error})";

    private sealed record FlowOutcome(string Reply, string ActionSummary, string AuditAction, MessageKind Kind = MessageKind.AgentReply);
}
