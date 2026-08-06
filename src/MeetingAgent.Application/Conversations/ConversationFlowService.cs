using MeetingAgent.Application.AI;
using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Calendar;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Application.Notifications;
using MeetingAgent.Domain.Auditing;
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
    private const string AudioNotProcessedPlaceholder = "🎤 Áudio (não processado)";
    private const string AudioNotUnderstoodPlaceholder = "🎤 Áudio (não compreendido)";

    private readonly IMeetingRepository _meetingRepository;
    private readonly IIntentClassifier _intentClassifier;
    private readonly ISpeechToTextService _speechToText;
    private readonly IRecipientInferenceService _recipientInference;
    private readonly IMessageDispatcher _messageDispatcher;
    private readonly ISlotSuggestionService _slotSuggestion;
    private readonly IRescheduleChoiceInterpreter _choiceInterpreter;
    private readonly IRescheduleRequestParser _rescheduleParser;
    private readonly IAvailabilityService _availability;
    private readonly IMeetingReschedulingService _rescheduling;
    private readonly IMeetingQuestionResponder _questionResponder;
    private readonly IAuditService _auditService;
    private readonly INotificationService _notificationService;
    private readonly IClock _clock;
    private readonly AgentOptions _options;

    public ConversationFlowService(
        IMeetingRepository meetingRepository,
        IIntentClassifier intentClassifier,
        ISpeechToTextService speechToText,
        IRecipientInferenceService recipientInference,
        IMessageDispatcher messageDispatcher,
        ISlotSuggestionService slotSuggestion,
        IRescheduleChoiceInterpreter choiceInterpreter,
        IRescheduleRequestParser rescheduleParser,
        IAvailabilityService availability,
        IMeetingReschedulingService rescheduling,
        IMeetingQuestionResponder questionResponder,
        IAuditService auditService,
        INotificationService notificationService,
        IClock clock,
        IOptions<AgentOptions> options)
    {
        _meetingRepository = meetingRepository;
        _intentClassifier = intentClassifier;
        _speechToText = speechToText;
        _recipientInference = recipientInference;
        _messageDispatcher = messageDispatcher;
        _slotSuggestion = slotSuggestion;
        _choiceInterpreter = choiceInterpreter;
        _rescheduleParser = rescheduleParser;
        _availability = availability;
        _rescheduling = rescheduling;
        _questionResponder = questionResponder;
        _auditService = auditService;
        _notificationService = notificationService;
        _clock = clock;
        _options = options.Value;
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

        return await ProcessAsync(meeting, message, MessageKind.ClientReply, cancellationToken);
    }

    // RF51: recebe o áudio, transcreve e reusa o mesmo fluxo do texto (RG-CANAL). A resolução da
    // reunião pelo telefone é idêntica à do texto (RG-AUDIO.4).
    public async Task<ConversationFlowResult?> ProcessInboundAudioReplyAsync(
        MessageChannel channel,
        string senderAddress,
        InboundAudio audio,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(senderAddress) || audio is null)
            return null;

        if (channel != MessageChannel.WhatsApp)
            return null;

        var meeting = await _meetingRepository.GetActiveByClientPhoneAsync(senderAddress, cancellationToken);
        if (meeting is null)
            return null;

        // Download vazio (falha ao baixar a mídia) é tratado como falha de transcrição (RF60).
        var transcription = audio.IsEmpty
            ? SpeechToTextResult.Failed()
            : await _speechToText.TranscribeAsync(new SpeechToTextRequest(audio.Content, audio.MimeType), cancellationToken);

        return await ProcessTranscriptionAsync(meeting, transcription, cancellationToken);
    }

    // RG-AUDIO.2/RG-AUDIO.3: decide entre seguir o fluxo (transcrição confiável) ou pedir repetição.
    private async Task<ConversationFlowResult> ProcessTranscriptionAsync(
        Meeting meeting,
        SpeechToTextResult transcription,
        CancellationToken cancellationToken)
    {
        // RF60: falha técnica; não responde sobre conteúdo não interpretado.
        if (transcription.Status == SpeechToTextStatus.Failed)
            return await ReplyToAudioWithoutIntentAsync(
                meeting,
                AudioNotProcessedPlaceholder,
                ConversationReplyTemplates.AudioNotProcessed(),
                "Falha ao transcrever o áudio do cliente",
                cancellationToken);

        // RF55/RF56: baixa confiança; pede repetição sem supor.
        if (transcription.Status == SpeechToTextStatus.LowConfidence || string.IsNullOrWhiteSpace(transcription.Text))
            return await ReplyToLowConfidenceAudioAsync(meeting, transcription.Text, cancellationToken);

        // RF51/RG-CANAL: transcrição confiável segue o mesmo fluxo do texto, marcada como áudio (RF59).
        return await ProcessAsync(meeting, transcription.Text, MessageKind.ClientAudio, cancellationToken);
    }

    // RF56: quando dá para identificar a intenção mas não o dado, o pedido de repetição é contextual.
    private async Task<ConversationFlowResult> ReplyToLowConfidenceAudioAsync(
        Meeting meeting,
        string partialText,
        CancellationToken cancellationToken)
    {
        var reply = ConversationReplyTemplates.AudioNotUnderstood();
        var summary = "Áudio não compreendido (baixa confiança)";

        if (!string.IsNullOrWhiteSpace(partialText))
        {
            var intent = await _intentClassifier.ClassifyAsync(new IntentClassificationRequest(partialText), cancellationToken);
            var request = _rescheduleParser.Parse(partialText, _clock.LocalNow);

            if (intent.Intent == IntentType.Reschedule && !request.HasExplicitDateTime)
            {
                reply = ConversationReplyTemplates.AudioRescheduleTimeNotUnderstood();
                summary = "Áudio de reagendamento sem horário identificado";
            }
        }

        return await ReplyToAudioWithoutIntentAsync(meeting, AudioNotUnderstoodPlaceholder, reply, summary, cancellationToken);
    }

    // Registra o áudio recebido (RF59), envia o pedido de repetição e audita — sem ação de negócio,
    // pois não houve transcrição confiável (RG-AUDIO.3).
    private async Task<ConversationFlowResult> ReplyToAudioWithoutIntentAsync(
        Meeting meeting,
        string inboundPlaceholder,
        string reply,
        string auditSummary,
        CancellationToken cancellationToken)
    {
        var recipient = _recipientInference.Resolve(meeting.Client);
        var conversation = meeting.Conversation ?? meeting.StartConversation(recipient.Channel);

        conversation.AddInboundMessage(inboundPlaceholder, IntentType.NotUnderstood, 0d, MessageKind.ClientAudio);

        var delivery = await _messageDispatcher.SendAsync(
            new OutboundMessage(conversation.Channel, recipient.Destination ?? string.Empty, reply),
            cancellationToken);

        conversation.AddOutboundMessage(reply, BuildActionTaken(auditSummary, delivery), MessageKind.AgentReply);

        await _auditService.RecordAsync(AuditActions.ConversationReplied, $"Reunião {meeting.Id}: {auditSummary}", cancellationToken);
        await _meetingRepository.SaveChangesAsync(cancellationToken);

        return new ConversationFlowResult(IntentType.NotUnderstood, meeting.Status, reply);
    }

    private async Task<ConversationFlowResult> ProcessAsync(
        Meeting meeting,
        string clientMessage,
        MessageKind inboundKind,
        CancellationToken cancellationToken)
    {
        var recipient = _recipientInference.Resolve(meeting.Client);
        var conversation = meeting.Conversation ?? meeting.StartConversation(recipient.Channel);

        var intent = await _intentClassifier.ClassifyAsync(new IntentClassificationRequest(clientMessage), cancellationToken);
        conversation.AddInboundMessage(clientMessage, intent.Intent, intent.Confidence, inboundKind);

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

        var request = _rescheduleParser.Parse(clientMessage, _clock.LocalNow);

        if (meeting.Status == MeetingStatus.RescheduleRequested)
            return await HandleRescheduleAsync(meeting, intent, clientMessage, request, awaitingChoice: true, cancellationToken);

        // RF41/RF45: um horário explícito diferente do atual é uma proposta de reagendamento,
        // mesmo quando a frase ("pode ser…") seria classificada como confirmação.
        if (intent == IntentType.Reschedule || IsNewTimeProposal(meeting, request, intent))
            return await HandleRescheduleAsync(meeting, intent, clientMessage, request, awaitingChoice: false, cancellationToken);

        return intent switch
        {
            IntentType.Confirm => Confirm(meeting),
            IntentType.Cancel => Cancel(meeting),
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
            _clock.ToLocal(meeting.ScheduledAtUtc),
            meeting.Context?.EndUtc is { } endUtc ? _clock.ToLocal(endUtc) : null,
            meeting.MeetingType,
            meeting.MeetingLink,
            meeting.Context?.Observations);

        var reply = await _questionResponder.AnswerAsync(context, cancellationToken);
        return new FlowOutcome(reply, "Dúvida do cliente respondida", AuditActions.ConversationReplied);
    }

    // RF41: cliente propôs uma data/horário específicos, diferentes do horário atual (Fluxo B).
    private bool IsNewTimeProposal(Meeting meeting, RescheduleRequest request, IntentType intent)
    {
        if (!request.HasExplicitDateTime || intent is IntentType.Cancel or IntentType.DelayNotice)
            return false;

        return request.ToLocalDateTime()!.Value != _clock.ToLocal(meeting.ScheduledAtUtc);
    }

    private async Task<FlowOutcome> HandleRescheduleAsync(
        Meeting meeting,
        IntentType intent,
        string clientMessage,
        RescheduleRequest request,
        bool awaitingChoice,
        CancellationToken cancellationToken)
    {
        if (intent == IntentType.Cancel)
            return Cancel(meeting);

        if (!meeting.CanRescheduleAutomatically(_options.MaxConsecutiveReschedules))
            return Escalate(meeting);

        // RF41/RF45: um horário informado explicitamente tem prioridade, inclusive sobre as 3 sugestões.
        if (request.HasExplicitDateTime)
            return await ConfirmRescheduleAsync(meeting, request.ToLocalDateTime()!.Value, requireCalendarWrite: true, cancellationToken);

        // Cliente pediu para remarcar novamente → reinicia a proposta (Fluxo A).
        if (intent == IntentType.Reschedule)
            return await StartRescheduleAsync(meeting, cancellationToken);

        // Aguardando a escolha entre as opções propostas (Fluxo A).
        if (awaitingChoice)
            return await HandleSlotChoiceAsync(meeting, intent, clientMessage, cancellationToken);

        return await StartRescheduleAsync(meeting, cancellationToken);
    }

    private async Task<FlowOutcome> HandleSlotChoiceAsync(Meeting meeting, IntentType intent, string clientMessage, CancellationToken cancellationToken)
    {
        var chosen = _choiceInterpreter.Interpret(clientMessage, meeting.ProposedRescheduleSlots);

        if (chosen is null && intent == IntentType.Confirm && meeting.ProposedRescheduleSlots.Count > 0)
            chosen = meeting.ProposedRescheduleSlots[0];

        if (chosen is null)
            return new FlowOutcome(
                ConversationReplyTemplates.RescheduleProposal(ToLocalSlots(meeting.ProposedRescheduleSlots)),
                "Aguardando escolha de horário",
                AuditActions.ConversationRescheduleRequested,
                MessageKind.Reschedule);

        // RF50: revalida a disponibilidade e grava no Calendar (RF43) antes de confirmar (RF47).
        return await ConfirmRescheduleAsync(meeting, _clock.ToLocal(chosen.Value), requireCalendarWrite: false, cancellationToken);
    }

    // Fluxo B (RF41) e confirmação de escolha do Fluxo A: valida disponibilidade (RF42/RF50),
    // grava no Calendar (RF43) e só então confirma ao cliente (RF47).
    private async Task<FlowOutcome> ConfirmRescheduleAsync(Meeting meeting, DateTime desiredLocal, bool requireCalendarWrite, CancellationToken cancellationToken)
    {
        var outcome = await _rescheduling.TryRescheduleAsync(meeting, desiredLocal, requireCalendarWrite, cancellationToken);

        switch (outcome.Kind)
        {
            case RescheduleOutcomeKind.Confirmed:
                var whenLocal = outcome.WhenLocal!.Value;
                return new FlowOutcome(
                    ConversationReplyTemplates.RescheduleDone(whenLocal),
                    $"Reagendado para {whenLocal:dd/MM HH:mm}",
                    AuditActions.ConversationRescheduled,
                    MessageKind.Reschedule);

            case RescheduleOutcomeKind.AlternativeAvailable:
                var alternativeLocal = outcome.WhenLocal!.Value;
                meeting.RequestReschedule(new[] { _clock.ToUtc(alternativeLocal) }); // aguarda o "sim" do cliente
                return new FlowOutcome(
                    ConversationReplyTemplates.RescheduleAlternative(alternativeLocal),
                    $"Horário indisponível; oferecida alternativa {alternativeLocal:dd/MM HH:mm}",
                    AuditActions.ConversationRescheduleRequested,
                    MessageKind.Reschedule);

            case RescheduleOutcomeKind.CalendarFailed:
                return new FlowOutcome(
                    ConversationReplyTemplates.RescheduleCalendarFailed(),
                    "Falha ao gravar o reagendamento no Calendar",
                    AuditActions.ConversationReplied,
                    MessageKind.Reschedule);

            default: // NoAvailability
                meeting.EscalateToHuman();
                return new FlowOutcome(
                    ConversationReplyTemplates.RescheduleNoAvailability(),
                    "Sem horário disponível; escalado para atendente",
                    AuditActions.ConversationEscalated);
        }
    }

    private async Task<FlowOutcome> StartRescheduleAsync(Meeting meeting, CancellationToken cancellationToken)
    {
        var slots = await SuggestAvailableSlotsAsync(meeting, cancellationToken);
        meeting.RequestReschedule(slots);

        return new FlowOutcome(
            ConversationReplyTemplates.RescheduleProposal(ToLocalSlots(slots)),
            "Horários propostos para reagendamento",
            AuditActions.ConversationRescheduleRequested,
            MessageKind.Reschedule);
    }

    // RF46: as sugestões padrão são filtradas pela disponibilidade real do implantador (RF42).
    private async Task<IReadOnlyList<DateTime>> SuggestAvailableSlotsAsync(Meeting meeting, CancellationToken cancellationToken)
    {
        var target = _options.SuggestedSlotsCount;
        var candidates = _slotSuggestion.SuggestNextSlots(meeting.ScheduledAtUtc, target * 4);
        var available = new List<DateTime>(target);

        foreach (var candidate in candidates)
        {
            if (available.Count >= target)
                break;

            if (await _availability.IsAvailableAsync(meeting, _clock.ToLocal(candidate), cancellationToken))
                available.Add(candidate);
        }

        // Sem disponibilidade confirmada (ex.: Calendar offline), mantém a sugestão determinística (RG-REAG.4).
        return available.Count > 0 ? available : candidates.Take(target).ToList();
    }

    // Converte horários armazenados em UTC para o horário local antes de exibir ao cliente (RG-TZ.3).
    private IReadOnlyList<DateTime> ToLocalSlots(IReadOnlyList<DateTime> slotsUtc)
        => slotsUtc.Select(_clock.ToLocal).ToList();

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
