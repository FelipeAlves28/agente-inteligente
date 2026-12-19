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
    private readonly IMeetingConfirmationService _confirmation;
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
        IMeetingConfirmationService confirmation,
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
        _confirmation = confirmation;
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

        if (channel != MessageChannel.WhatsApp)
            return null;

        var meeting = await _meetingRepository.GetActiveByClientPhoneAsync(senderAddress, cancellationToken);
        if (meeting is null)
            return null;

        return await ProcessAsync(meeting, message, MessageKind.ClientReply, cancellationToken);
    }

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

        var transcription = audio.IsEmpty
            ? SpeechToTextResult.Failed()
            : await _speechToText.TranscribeAsync(new SpeechToTextRequest(audio.Content, audio.MimeType), cancellationToken);

        return await ProcessTranscriptionAsync(meeting, transcription, cancellationToken);
    }

    private async Task<ConversationFlowResult> ProcessTranscriptionAsync(
        Meeting meeting,
        SpeechToTextResult transcription,
        CancellationToken cancellationToken)
    {
        if (transcription.Status == SpeechToTextStatus.Failed)
            return await ReplyToAudioWithoutIntentAsync(
                meeting,
                AudioNotProcessedPlaceholder,
                ConversationReplyTemplates.AudioNotProcessed(),
                "Falha ao transcrever o áudio do cliente",
                cancellationToken);

        if (transcription.Status == SpeechToTextStatus.LowConfidence || string.IsNullOrWhiteSpace(transcription.Text))
            return await ReplyToLowConfidenceAudioAsync(meeting, transcription.Text, cancellationToken);

        return await ProcessAsync(meeting, transcription.Text, MessageKind.ClientAudio, cancellationToken);
    }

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

            if (intent.Intent == IntentType.Reschedule && !request.HasTime)
            {
                reply = ConversationReplyTemplates.AudioRescheduleTimeNotUnderstood();
                summary = "Áudio de reagendamento sem horário identificado";
            }
        }

        return await ReplyToAudioWithoutIntentAsync(meeting, AudioNotUnderstoodPlaceholder, reply, summary, cancellationToken);
    }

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
            AuditActions.ConversationConfirmationFailed => NotificationReason.ConfirmationFailed,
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

        if (intent == IntentType.Cancel)
            return Cancel(meeting);

        var request = _rescheduleParser.Parse(clientMessage, _clock.LocalNow);
        var requestedLocal = ResolveRequestedLocal(meeting, request);
        var isNewTimeProposal = requestedLocal is { } proposed && proposed != _clock.ToLocal(meeting.ScheduledAtUtc);
        var awaitingChoice = meeting.Status == MeetingStatus.RescheduleRequested;

        if (isNewTimeProposal)
            return await RescheduleActionAsync(meeting, () => ProposeRequestedTimeAsync(meeting, requestedLocal!.Value, cancellationToken));

        if (intent == IntentType.Greeting)
            return new FlowOutcome(
                ConversationReplyTemplates.GreetingAck(meeting.Client.ContactName),
                "Cliente cumprimentou",
                AuditActions.ConversationReplied);

        if (intent == IntentType.Question)
            return await AnswerQuestionAsync(meeting, clientMessage, cancellationToken);

        if (intent == IntentType.DelayNotice)
            return new FlowOutcome(
                ConversationReplyTemplates.DelayAck(),
                "Cliente avisou atraso",
                AuditActions.ConversationReplied);

        if (awaitingChoice)
            return await RescheduleActionAsync(meeting, () => HandleSlotChoiceAsync(meeting, intent, clientMessage, cancellationToken));

        if (intent == IntentType.Reschedule)
            return await RescheduleActionAsync(meeting, () => StartRescheduleAsync(meeting, cancellationToken));

        if (intent == IntentType.Confirm)
            return await ConfirmAsync(meeting, cancellationToken);

        return new FlowOutcome(
            ConversationReplyTemplates.ClarificationRequest(),
            "Mensagem não compreendida",
            AuditActions.ConversationReplied);
    }

    private async Task<FlowOutcome> RescheduleActionAsync(Meeting meeting, Func<Task<FlowOutcome>> action)
        => meeting.CanRescheduleAutomatically(_options.MaxConsecutiveReschedules)
            ? await action()
            : Escalate(meeting);

    private DateTime? ResolveRequestedLocal(Meeting meeting, RescheduleRequest request)
    {
        if (!request.HasTime)
            return null;

        var meetingLocalDate = DateOnly.FromDateTime(_clock.ToLocal(meeting.ScheduledAtUtc));
        return request.ResolveLocalDateTime(meetingLocalDate);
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

    private async Task<FlowOutcome> ProposeRequestedTimeAsync(Meeting meeting, DateTime desiredLocal, CancellationToken cancellationToken)
    {
        var availability = await _rescheduling.CheckAvailabilityAsync(meeting, desiredLocal, cancellationToken);

        switch (availability.Kind)
        {
            case RescheduleOutcomeKind.RequestedAvailable:
                meeting.RequestReschedule(new[] { _clock.ToUtc(desiredLocal) });
                return new FlowOutcome(
                    ConversationReplyTemplates.RescheduleRequestedTimeAvailable(desiredLocal),
                    $"Horário solicitado disponível {desiredLocal:dd/MM HH:mm}; aguardando confirmação",
                    AuditActions.ConversationRescheduleRequested,
                    MessageKind.Reschedule);

            case RescheduleOutcomeKind.AlternativeAvailable:
                var alternativeLocal = availability.WhenLocal!.Value;
                meeting.RequestReschedule(new[] { _clock.ToUtc(alternativeLocal) });
                return new FlowOutcome(
                    ConversationReplyTemplates.RescheduleAlternative(alternativeLocal),
                    $"Horário indisponível; oferecida alternativa {alternativeLocal:dd/MM HH:mm}",
                    AuditActions.ConversationRescheduleRequested,
                    MessageKind.Reschedule);

            case RescheduleOutcomeKind.NoAvailability when availability.Reason == UnavailableReason.Weekend:
                return await ProposeWeekendAlternativesAsync(meeting, desiredLocal, cancellationToken);

            case RescheduleOutcomeKind.NoAvailability when availability.Reason == UnavailableReason.OutsideBusinessHours:
                return new FlowOutcome(
                    ConversationReplyTemplates.OutsideBusinessHoursReply(desiredLocal),
                    $"Horário fora do expediente: {desiredLocal:HH:mm}",
                    AuditActions.ConversationReplied);

            default:
                meeting.EscalateToHuman();
                return new FlowOutcome(
                    ConversationReplyTemplates.RescheduleNoAvailability(),
                    "Sem horário disponível; escalado para atendente",
                    AuditActions.ConversationEscalated);
        }
    }

    private async Task<FlowOutcome> ProposeWeekendAlternativesAsync(Meeting meeting, DateTime weekendLocal, CancellationToken cancellationToken)
    {
        var weekendUtc = _clock.ToUtc(weekendLocal.Date);
        var target = _options.SuggestedSlotsCount;
        var candidates = _slotSuggestion.SuggestNextSlots(weekendUtc, target * 4);

        var available = new List<DateTime>(target);
        foreach (var candidate in candidates)
        {
            if (available.Count >= target)
                break;

            if (await _availability.IsAvailableAsync(meeting, _clock.ToLocal(candidate), cancellationToken))
                available.Add(candidate);
        }

        var slots = available.Count > 0 ? available : candidates.Take(target).ToList();
        meeting.RequestReschedule(slots);

        return new FlowOutcome(
            ConversationReplyTemplates.WeekendNoBusiness(weekendLocal.DayOfWeek, ToLocalSlots(slots)),
            $"Fim de semana — proposta de horários a partir de {ToLocalSlots(slots).FirstOrDefault():dd/MM}",
            AuditActions.ConversationRescheduleRequested,
            MessageKind.Reschedule);
    }

    private async Task<FlowOutcome> HandleSlotChoiceAsync(Meeting meeting, IntentType intent, string clientMessage, CancellationToken cancellationToken)
    {
        var chosen = _choiceInterpreter.Interpret(clientMessage, meeting.ProposedRescheduleSlots);
        if (chosen is not null)
            return await FinalizeRescheduleAsync(meeting, _clock.ToLocal(chosen.Value), cancellationToken);

        if (intent == IntentType.Reschedule || WantsDifferentOptions(clientMessage))
            return await StartRescheduleAsync(meeting, cancellationToken);

        if (intent == IntentType.Confirm && meeting.ProposedRescheduleSlots.Count > 0)
            return await FinalizeRescheduleAsync(meeting, _clock.ToLocal(meeting.ProposedRescheduleSlots[0]), cancellationToken);

        return new FlowOutcome(
            ConversationReplyTemplates.RescheduleProposal(ToLocalSlots(meeting.ProposedRescheduleSlots)),
            "Aguardando escolha de horário",
            AuditActions.ConversationRescheduleRequested,
            MessageKind.Reschedule);
    }

    private async Task<FlowOutcome> FinalizeRescheduleAsync(Meeting meeting, DateTime desiredLocal, CancellationToken cancellationToken)
    {
        var outcome = await _rescheduling.TryRescheduleAsync(meeting, desiredLocal, requireCalendarWrite: false, cancellationToken);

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
                meeting.RequestReschedule(new[] { _clock.ToUtc(alternativeLocal) });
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

            default:
                meeting.EscalateToHuman();
                return new FlowOutcome(
                    ConversationReplyTemplates.RescheduleNoAvailability(),
                    "Sem horário disponível; escalado para atendente",
                    AuditActions.ConversationEscalated);
        }
    }

    private static bool WantsDifferentOptions(string clientMessage)
    {
        var normalized = Normalize(clientMessage);
        return normalized.Contains("outro")
            || normalized.Contains("outra")
            || normalized.Contains("nenhum")
            || normalized.Contains("nao ");
    }

    private static string Normalize(string message)
    {
        var lowered = message.ToLowerInvariant();
        var decomposed = lowered.Normalize(System.Text.NormalizationForm.FormD);
        var builder = new System.Text.StringBuilder(decomposed.Length);

        foreach (var character in decomposed)
        {
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(character) != System.Globalization.UnicodeCategory.NonSpacingMark)
                builder.Append(character);
        }

        return builder.ToString().Normalize(System.Text.NormalizationForm.FormC);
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

    private async Task<IReadOnlyList<DateTime>> SuggestAvailableSlotsAsync(Meeting meeting, CancellationToken cancellationToken)
    {
        var target = _options.SuggestedSlotsCount;
        var candidates = _slotSuggestion.SuggestNextSlots(meeting.ScheduledAtUtc, target * 8);

        var boundaryUtc = meeting.ProposedRescheduleSlots.Count > 0
            ? meeting.ProposedRescheduleSlots.Max()
            : meeting.ScheduledAtUtc;

        var fresh = candidates.Where(candidate => candidate > boundaryUtc).ToList();
        var available = new List<DateTime>(target);

        foreach (var candidate in fresh)
        {
            if (available.Count >= target)
                break;

            if (await _availability.IsAvailableAsync(meeting, _clock.ToLocal(candidate), cancellationToken))
                available.Add(candidate);
        }

        return available.Count > 0 ? available : fresh.Take(target).ToList();
    }

    private IReadOnlyList<DateTime> ToLocalSlots(IReadOnlyList<DateTime> slotsUtc)
        => slotsUtc.Select(_clock.ToLocal).ToList();

    private async Task<FlowOutcome> ConfirmAsync(Meeting meeting, CancellationToken cancellationToken)
    {
        var outcome = await _confirmation.TryConfirmAsync(meeting, cancellationToken);

        if (outcome.Kind == ConfirmationOutcomeKind.CalendarFailed)
            return new FlowOutcome(
                ConversationReplyTemplates.ConfirmationFailed(),
                "Falha ao registrar a confirmação no Google Calendar",
                AuditActions.ConversationConfirmationFailed);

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
            "O cliente cancelou a reunião e não solicitou reagendamento. É necessário entrar em contato diretamente com o cliente.",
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
