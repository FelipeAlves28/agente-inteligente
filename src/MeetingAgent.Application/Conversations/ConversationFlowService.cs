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

            if (intent.Intent == IntentType.Reschedule && !request.HasTime)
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

        // Cancelamento tem prioridade e vale em qualquer estado (RF06/RG-REAG).
        if (intent == IntentType.Cancel)
            return Cancel(meeting);

        var request = _rescheduleParser.Parse(clientMessage, _clock.LocalNow);
        var requestedLocal = ResolveRequestedLocal(meeting, request);
        var isNewTimeProposal = requestedLocal is { } proposed && proposed != _clock.ToLocal(meeting.ScheduledAtUtc);
        var awaitingChoice = meeting.Status == MeetingStatus.RescheduleRequested;

        // RF41/RF45: um horário explícito é uma proposta de reagendamento e prevalece sobre a
        // classificação fraca de saudação/pergunta (ex.: "pode mudar para 11:30?" traz um "?").
        if (isNewTimeProposal)
            return await RescheduleActionAsync(meeting, () => ProposeRequestedTimeAsync(meeting, requestedLocal!.Value, cancellationToken));

        // Saudação e pergunta são informativas: consultam o contexto e não alteram o estado (RG-SAUD.1).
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

    // RF09: qualquer ação de reagendamento respeita o limite; ao exceder, escala para o humano.
    private async Task<FlowOutcome> RescheduleActionAsync(Meeting meeting, Func<Task<FlowOutcome>> action)
        => meeting.CanRescheduleAutomatically(_options.MaxConsecutiveReschedules)
            ? await action()
            : Escalate(meeting);

    // Resolve o horário local pedido pelo cliente: usa a data informada ou, na ausência, a
    // data atual da reunião (RF41/RF45). Retorna nulo quando não há horário na mensagem.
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

    // Fluxo B (RF41/RF45/RF50): consulta a disponibilidade do horário solicitado e devolve uma
    // proposta para o cliente confirmar — não grava no Calendar antes do "sim" (RF47).
    // RG-EXP.4: distingue o motivo da indisponibilidade (fim de semana, fora do expediente, conflito).
    private async Task<FlowOutcome> ProposeRequestedTimeAsync(Meeting meeting, DateTime desiredLocal, CancellationToken cancellationToken)
    {
        var availability = await _rescheduling.CheckAvailabilityAsync(meeting, desiredLocal, cancellationToken);

        switch (availability.Kind)
        {
            case RescheduleOutcomeKind.RequestedAvailable:
                meeting.RequestReschedule(new[] { _clock.ToUtc(desiredLocal) }); // aguarda o "sim" do cliente
                return new FlowOutcome(
                    ConversationReplyTemplates.RescheduleRequestedTimeAvailable(desiredLocal),
                    $"Horário solicitado disponível {desiredLocal:dd/MM HH:mm}; aguardando confirmação",
                    AuditActions.ConversationRescheduleRequested,
                    MessageKind.Reschedule);

            case RescheduleOutcomeKind.AlternativeAvailable:
                var alternativeLocal = availability.WhenLocal!.Value;
                meeting.RequestReschedule(new[] { _clock.ToUtc(alternativeLocal) }); // aguarda o "sim" do cliente
                return new FlowOutcome(
                    ConversationReplyTemplates.RescheduleAlternative(alternativeLocal),
                    $"Horário indisponível; oferecida alternativa {alternativeLocal:dd/MM HH:mm}",
                    AuditActions.ConversationRescheduleRequested,
                    MessageKind.Reschedule);

            case RescheduleOutcomeKind.NoAvailability when availability.Reason == UnavailableReason.Weekend:
                // RF68/RF69/RF76: oferece horários da próxima segunda-feira em vez de escalar.
                return await ProposeWeekendAlternativesAsync(meeting, desiredLocal, cancellationToken);

            case RescheduleOutcomeKind.NoAvailability when availability.Reason == UnavailableReason.OutsideBusinessHours:
                // RF71: informa o limite de expediente; não escala nem propõe horários automaticamente.
                return new FlowOutcome(
                    ConversationReplyTemplates.OutsideBusinessHoursReply(desiredLocal),
                    $"Horário fora do expediente: {desiredLocal:HH:mm}",
                    AuditActions.ConversationReplied);

            default: // NoAvailability com Conflict ou sem motivo: escala para humano.
                meeting.EscalateToHuman();
                return new FlowOutcome(
                    ConversationReplyTemplates.RescheduleNoAvailability(),
                    "Sem horário disponível; escalado para atendente",
                    AuditActions.ConversationEscalated);
        }
    }

    // RF68/RF69/RF76: quando o cliente pede fim de semana, propõe horários da segunda-feira seguinte.
    // Reutiliza SlotSuggestionService com base no próprio fim de semana — SuggestNextSlots já pula
    // sábado/domingo e aterra na segunda naturalmente.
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

        // Fallback determinístico (RG-REAG.4/RNF07): sem Calendar, mantém as sugestões.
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

        // RF07/RG-REAG: o cliente não escolheu e recusou/pediu outros horários → propõe uma rodada
        // nova, avançando os dias/períodos em vez de repetir. Prevalece sobre o "sim" genérico, pois
        // frases como "pode ser outro?" seriam classificadas como confirmação.
        if (intent == IntentType.Reschedule || WantsDifferentOptions(clientMessage))
            return await StartRescheduleAsync(meeting, cancellationToken);

        // "Sim/pode confirmar" sem indicar qual → assume a primeira opção proposta.
        if (intent == IntentType.Confirm && meeting.ProposedRescheduleSlots.Count > 0)
            return await FinalizeRescheduleAsync(meeting, _clock.ToLocal(meeting.ProposedRescheduleSlots[0]), cancellationToken);

        // RG07.2: escolha não identificada; reapresenta as opções atuais.
        return new FlowOutcome(
            ConversationReplyTemplates.RescheduleProposal(ToLocalSlots(meeting.ProposedRescheduleSlots)),
            "Aguardando escolha de horário",
            AuditActions.ConversationRescheduleRequested,
            MessageKind.Reschedule);
    }

    // Finalização (após o cliente confirmar um horário): revalida a disponibilidade (RF42/RF50),
    // grava no Calendar (RF43) e só então confirma ao cliente (RF47).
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

    // Sinais de que o cliente recusou as opções e quer outras (RF07/RG-REAG): pedido genérico
    // por "outro"/"nenhum"/negação, sem indicar um horário específico.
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

    // RF07/RF46: gera as sugestões padrão (D+1 manhã, D+1 tarde, D+2 …), filtra pela disponibilidade
    // real do implantador (RF42) e avança a cada nova rodada — quando o cliente rejeita e pede outros
    // horários, propõe os seguintes em vez de repetir os mesmos (RG-REAG).
    private async Task<IReadOnlyList<DateTime>> SuggestAvailableSlotsAsync(Meeting meeting, CancellationToken cancellationToken)
    {
        var target = _options.SuggestedSlotsCount;
        var candidates = _slotSuggestion.SuggestNextSlots(meeting.ScheduledAtUtc, target * 8);

        // Avança para além do último horário já proposto, garantindo opções novas a cada rodada.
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

        // Sem disponibilidade confirmada (ex.: Calendar offline), mantém a sugestão determinística (RG-REAG.4).
        return available.Count > 0 ? available : fresh.Take(target).ToList();
    }

    // Converte horários armazenados em UTC para o horário local antes de exibir ao cliente (RG-TZ.3).
    private IReadOnlyList<DateTime> ToLocalSlots(IReadOnlyList<DateTime> slotsUtc)
        => slotsUtc.Select(_clock.ToLocal).ToList();

    // RF06/RF64/RF65: executa a operação de confirmação e só atualiza o status após o sucesso.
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

    // RF62: mensagem ao implantador orienta o contato direto com o cliente.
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
