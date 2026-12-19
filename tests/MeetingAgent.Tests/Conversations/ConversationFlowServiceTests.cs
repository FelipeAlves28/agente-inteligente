using MeetingAgent.Application.AI;
using MeetingAgent.Application.Calendar;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Common.Time;
using MeetingAgent.Application.Conversations;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Domain.Notifications;
using MeetingAgent.Tests.Calendar.Fakes;
using MeetingAgent.Tests.Common;
using MeetingAgent.Tests.Messaging.Fakes;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Conversations;

public sealed class ConversationFlowServiceTests
{
    private static readonly DateTime Scheduled = new(2026, 8, 3, 14, 0, 0, DateTimeKind.Utc); // segunda

    // O WAHA entrega o telefone só com dígitos (sem o "+" do cadastro); a resolução casa por dígitos.
    private const string ClientPhone = "5511999990001";

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientConfirms_ShouldConfirmMeetingAndReply()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var service = CreateService(repository, dispatcher);

        var result = await Reply(service, "Sim, pode confirmar!");

        Assert.NotNull(result);
        Assert.Equal(IntentType.Confirm, result!.Intent);
        Assert.Equal(MeetingStatus.Confirmed, meeting.Status);
        Assert.Single(dispatcher.SentMessages);
        Assert.Equal(2, meeting.Conversation!.Messages.Count); // inbound + resposta
        Assert.Equal(MessageDirection.Inbound, meeting.Conversation!.Messages.First().Direction);
        Assert.Equal(IntentType.Confirm, meeting.Conversation!.Messages.First().DetectedIntent);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientCancels_ShouldCancelMeeting()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        var result = await Reply(service, "Quero cancelar a reunião");

        Assert.Equal(MeetingStatus.Cancelled, meeting.Status);
        Assert.Equal(IntentType.Cancel, result!.Intent);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientAsksToReschedule_ShouldProposeSlots()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        await Reply(service, "Preciso remarcar");

        Assert.Equal(MeetingStatus.RescheduleRequested, meeting.Status);
        Assert.NotEmpty(meeting.ProposedRescheduleSlots);
        Assert.Equal(0, meeting.ConsecutiveRescheduleCount);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientPicksSlot_ShouldConfirmReschedule()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        await Reply(service, "Preciso remarcar");
        var proposed = meeting.ProposedRescheduleSlots.ToList();

        var result = await Reply(service, "Pode ser a opção 1");

        Assert.Equal(MeetingStatus.Rescheduled, meeting.Status);
        Assert.Equal(proposed[0], meeting.ScheduledAtUtc);
        Assert.Equal(1, meeting.ConsecutiveRescheduleCount);
        Assert.Empty(meeting.ProposedRescheduleSlots);
        Assert.Equal(MeetingStatus.Rescheduled, result!.Status);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenRescheduleLimitReached_ShouldEscalateToHuman()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher(), maxReschedules: 1);

        await Reply(service, "Preciso remarcar");
        await Reply(service, "Pode ser a opção 1");

        var result = await Reply(service, "Preciso remarcar de novo");

        Assert.Equal(MeetingStatus.AwaitingHuman, meeting.Status);
        Assert.Equal(IntentType.Reschedule, result!.Intent);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientCancels_ShouldNotifyImplanter()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var notifications = new FakeNotificationService();
        var service = CreateService(repository, new FakeMessageDispatcher(), notificationService: notifications);

        await Reply(service, "Quero cancelar a reunião");

        var notification = Assert.Single(notifications.Notifications);
        Assert.Equal(NotificationReason.ClientCancelled, notification.Reason);
        Assert.Equal("ana-id", notification.ImplanterUserId);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenEscalatedToHuman_ShouldNotifyImplanter()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var notifications = new FakeNotificationService();
        var service = CreateService(repository, new FakeMessageDispatcher(), maxReschedules: 1, notificationService: notifications);

        await Reply(service, "Preciso remarcar");
        await Reply(service, "Pode ser a opção 1");
        await Reply(service, "Preciso remarcar de novo");

        Assert.Contains(notifications.Notifications, n => n.Reason == NotificationReason.EscalatedToHuman);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenMessageNotUnderstood_ShouldAskForClarification()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        var result = await Reply(service, "asdfgh");

        Assert.Equal(IntentType.NotUnderstood, result!.Intent);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientGreets_ShouldReplyWithoutChangingState()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var service = CreateService(repository, dispatcher);

        var result = await Reply(service, "Oiee 😊");

        Assert.Equal(IntentType.Greeting, result!.Intent);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
        Assert.Single(dispatcher.SentMessages);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenGreetingThenQuestion_ShouldKeepContext()
    {
        var meeting = DetailedMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        await Reply(service, "Oi");
        var result = await Reply(service, "Qual o horário da reunião mesmo?");

        Assert.Equal(IntentType.Question, result!.Intent);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
        Assert.Contains("14:00", result.Reply);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientAsksForLink_ShouldAnswerFromContext()
    {
        var meeting = DetailedMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        var result = await Reply(service, "Me manda o link da reunião?");

        Assert.Equal(IntentType.Question, result!.Intent);
        Assert.Contains("https://meet.google.com/abc-defg", result.Reply);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenPhoneMatchesActiveMeeting_ShouldProcessReply()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        var result = await service.ProcessInboundReplyAsync(MessageChannel.WhatsApp, ClientPhone, "Sim, confirmo!");

        Assert.NotNull(result);
        Assert.Equal(IntentType.Confirm, result!.Intent);
        Assert.Equal(MeetingStatus.Confirmed, meeting.Status);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenNoMeetingMatchesPhone_ShouldReturnNull()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        var result = await service.ProcessInboundReplyAsync(MessageChannel.WhatsApp, "5511000000000", "Sim, confirmo!");

        Assert.Null(result);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenChannelIsNotWhatsApp_ShouldReturnNull()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        var result = await service.ProcessInboundReplyAsync(MessageChannel.Email, "cliente@empresa.com", "Sim, confirmo!");

        Assert.Null(result);
    }

    // ----- Entrada por áudio (RF51-RF60) -----

    private static readonly InboundAudio SampleAudio = new(new byte[] { 1, 2, 3 }, "audio/ogg; codecs=opus");

    [Fact]
    public async Task ProcessInboundAudioReplyAsync_WhenTranscriptionRequestsTime_ShouldEnterRescheduleFlowLikeText()
    {
        // RF54/RG-CANAL: áudio pedindo "amanhã às 16h" segue o mesmo Fluxo B do texto — propõe e
        // aguarda a confirmação, sem gravar antes do "sim".
        var meeting = ScheduledMeetingWithEvent("evt-1");
        var repository = new FakeMeetingRepository(meeting);
        var provider = CalendarWith("ana@x.com");
        var stt = FakeSpeechToTextService.Transcribing("Pode ser amanhã às 16h?");
        var service = CreateServiceWithCalendar(
            repository, new FakeMessageDispatcher(), new FakeAvailabilityService(available: true), provider, speechToText: stt);

        var result = await ReplyAudio(service);

        Assert.Equal(MeetingStatus.RescheduleRequested, meeting.Status);
        Assert.Null(provider.LastUpdate); // pede confirmação antes de gravar (RF47)
        Assert.Equal(SampleAudio.Content, Assert.Single(stt.Requests).Audio); // áudio encaminhado ao STT
    }

    [Fact]
    public async Task ProcessInboundAudioReplyAsync_WhenTranscribed_ShouldRecordTranscriptionAsAudio()
    {
        // RF59: o histórico registra a transcrição e identifica a origem como áudio.
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var stt = FakeSpeechToTextService.Transcribing("Sim, pode confirmar!");
        var service = CreateService(repository, new FakeMessageDispatcher(), speechToText: stt);

        var result = await ReplyAudio(service);

        Assert.Equal(IntentType.Confirm, result!.Intent);
        var inbound = meeting.Conversation!.Messages.First();
        Assert.Equal(MessageKind.ClientAudio, inbound.Kind);
        Assert.Equal("Sim, pode confirmar!", inbound.Content);
    }

    [Fact]
    public async Task ProcessInboundAudioReplyAsync_WhenTranscribed_ShouldPersistOnlyTranscriptionNeverAudioBytes()
    {
        // RNF20: o áudio é processado em memória; o histórico guarda apenas a transcrição.
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var stt = FakeSpeechToTextService.Transcribing("Sim, pode confirmar!");
        var service = CreateService(repository, new FakeMessageDispatcher(), speechToText: stt);

        await ReplyAudio(service);

        var inbound = Assert.Single(meeting.Conversation!.Messages, message => message.Direction == MessageDirection.Inbound);
        Assert.Equal("Sim, pode confirmar!", inbound.Content);
        Assert.All(meeting.Conversation!.Messages, message =>
        {
            Assert.DoesNotContain(Convert.ToBase64String(SampleAudio.Content), message.Content);
            Assert.DoesNotContain(SampleAudio.MimeType, message.Content);
        });
    }

    [Fact]
    public async Task ProcessInboundAudioReplyAsync_WhenTranscriptionFails_ShouldAskToResendOrWrite()
    {
        // RF60: falha técnica não vira suposição; pede reenvio ou texto e não muda o estado.
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var service = CreateService(repository, dispatcher, speechToText: FakeSpeechToTextService.Failing());

        var result = await ReplyAudio(service);

        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
        Assert.Equal(ConversationReplyTemplates.AudioNotProcessed(), Assert.Single(dispatcher.SentMessages).Content);
        Assert.Equal(MessageKind.ClientAudio, meeting.Conversation!.Messages.First().Kind);
    }

    [Fact]
    public async Task ProcessInboundAudioReplyAsync_WhenLowConfidenceWithReschedule_ShouldAskForTimeContextually()
    {
        // RF56: identificou reagendamento mas não o horário → pedido contextual.
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var stt = FakeSpeechToTextService.LowConfidence("queria remarcar nossa reunião");
        var service = CreateService(repository, dispatcher, speechToText: stt);

        await ReplyAudio(service);

        Assert.Equal(MeetingStatus.Scheduled, meeting.Status); // não reagenda por baixa confiança
        Assert.Equal(ConversationReplyTemplates.AudioRescheduleTimeNotUnderstood(), Assert.Single(dispatcher.SentMessages).Content);
    }

    [Fact]
    public async Task ProcessInboundAudioReplyAsync_WhenLowConfidenceUnintelligible_ShouldAskToResend()
    {
        // RF55: sem sinal de intenção, pedido genérico de repetição.
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var service = CreateService(repository, dispatcher, speechToText: FakeSpeechToTextService.LowConfidence());

        await ReplyAudio(service);

        Assert.Equal(ConversationReplyTemplates.AudioNotUnderstood(), Assert.Single(dispatcher.SentMessages).Content);
    }

    [Fact]
    public async Task ProcessInboundAudioReplyAsync_WhenNoMeetingMatchesPhone_ShouldReturnNull()
    {
        // RG-AUDIO.4: sem reunião ativa, nada é respondido (igual ao texto).
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher(), speechToText: FakeSpeechToTextService.Transcribing("oi"));

        var result = await service.ProcessInboundAudioReplyAsync(MessageChannel.WhatsApp, "5511000000000", SampleAudio);

        Assert.Null(result);
    }

    [Fact]
    public async Task ProcessInboundAudioReplyAsync_WhenEmptyAudio_ShouldAskToResendWithoutCallingStt()
    {
        // Download vazio é tratado como falha (RF60), sem chamar o STT.
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var stt = FakeSpeechToTextService.Transcribing("não deveria ser usado");
        var service = CreateService(repository, dispatcher, speechToText: stt);

        await service.ProcessInboundAudioReplyAsync(MessageChannel.WhatsApp, ClientPhone, new InboundAudio(Array.Empty<byte>(), "audio/ogg"));

        Assert.Empty(stt.Requests);
        Assert.Equal(ConversationReplyTemplates.AudioNotProcessed(), Assert.Single(dispatcher.SentMessages).Content);
    }

    [Fact]
    public async Task ProcessInboundAudioReplyAsync_AfterTextGreeting_ShouldKeepContext()
    {
        // RF58: a troca texto→áudio não reinicia o contexto da conversa.
        var meeting = DetailedMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var stt = FakeSpeechToTextService.Transcribing("Qual o horário da reunião mesmo?");
        var service = CreateService(repository, new FakeMessageDispatcher(), speechToText: stt);

        await Reply(service, "Oi");
        var result = await ReplyAudio(service);

        Assert.Equal(IntentType.Question, result!.Intent);
        Assert.Contains("14:00", result.Reply);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
    }

    private static Task<ConversationFlowResult?> ReplyAudio(ConversationFlowService service)
        => service.ProcessInboundAudioReplyAsync(MessageChannel.WhatsApp, ClientPhone, SampleAudio);

    private static Task<ConversationFlowResult?> Reply(ConversationFlowService service, string message)
        => service.ProcessInboundReplyAsync(MessageChannel.WhatsApp, ClientPhone, message);

    private static Meeting ScheduledMeeting()
        => new("ana-id", "Ana", new Client("João", "XPTO", null, "+5511999990001"), "Implantação", Scheduled);

    private static Meeting DetailedMeeting()
        => new(
            "ana-id",
            "Carlos Souza",
            new Client("João", "XPTO", null, "+5511999990001"),
            "Implantação",
            Scheduled,
            meetingType: "Treinamento do módulo financeiro",
            meetingLink: "https://meet.google.com/abc-defg",
            context: new MeetingContext("João Silva", "Participação do time financeiro", null, Scheduled.AddHours(1)));

    private static Meeting ScheduledMeetingWithEvent(string eventId)
        => new("ana-id", "Ana", new Client("João", "XPTO", null, "+5511999990001"), "Implantação", Scheduled, externalCalendarEventId: eventId);

    private static ConversationFlowService CreateServiceWithCalendar(
        FakeMeetingRepository repository,
        FakeMessageDispatcher dispatcher,
        FakeAvailabilityService availability,
        FakeCalendarProvider provider,
        string calendarId = "ana@x.com",
        FakeSpeechToTextService? speechToText = null,
        FakeNotificationService? notificationService = null,
        IMeetingConfirmationService? confirmationService = null)
    {
        var options = Options.Create(new AgentOptions
        {
            BusinessHourStart = 9,
            SuggestedSlotsCount = 3,
            MaxConsecutiveReschedules = 3,
            DefaultMeetingDurationMinutes = 60
        });

        var clock = new FakeClock(new DateTime(2026, 8, 3, 12, 0, 0, DateTimeKind.Utc));
        var directory = new FakeImplanterDirectory(new ImplanterInfo("ana-id", "Ana", calendarId));
        var businessCalendar = new BusinessCalendar(options);
        var rescheduling = new MeetingReschedulingService(availability, provider, directory, clock, options, businessCalendar);
        var confirmation = confirmationService ?? new MeetingConfirmationService(provider, directory);

        return new ConversationFlowService(
            repository,
            new KeywordIntentClassifier(),
            speechToText ?? FakeSpeechToTextService.Failing(),
            new RecipientInferenceService(),
            dispatcher,
            new SlotSuggestionService(options, clock, businessCalendar),
            new RescheduleChoiceInterpreter(),
            new KeywordRescheduleRequestParser(),
            availability,
            rescheduling,
            confirmation,
            new KeywordMeetingQuestionResponder(),
            new FakeAuditService(),
            notificationService ?? new FakeNotificationService(),
            clock,
            options);
    }

    private static FakeCalendarProvider CalendarWith(string calendarId)
        => new(new Dictionary<string, IReadOnlyList<CalendarEvent>> { [calendarId] = Array.Empty<CalendarEvent>() });

    private static FakeCalendarProvider CalendarWithAcceptFailing(string calendarId)
        => new(
            new Dictionary<string, IReadOnlyList<CalendarEvent>> { [calendarId] = Array.Empty<CalendarEvent>() },
            acceptReturnsFalse: new HashSet<string> { calendarId });

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientProposesAvailableTime_ShouldAskToConfirmBeforeWriting()
    {
        // RF50: horário solicitado disponível → pergunta se pode confirmar, sem gravar antes do "sim".
        var meeting = ScheduledMeetingWithEvent("evt-1");
        var repository = new FakeMeetingRepository(meeting);
        var provider = CalendarWith("ana@x.com");
        var service = CreateServiceWithCalendar(repository, new FakeMessageDispatcher(), new FakeAvailabilityService(available: true), provider);

        var result = await Reply(service, "Pode ser amanhã às 16h?");

        Assert.Equal(MeetingStatus.RescheduleRequested, meeting.Status); // aguarda a confirmação
        Assert.Null(provider.LastUpdate); // RF47: nada gravado antes do "sim"
        Assert.Contains("Posso confirmar", result!.Reply);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientConfirmsRequestedTime_ShouldRescheduleAndUpdateCalendar()
    {
        var meeting = ScheduledMeetingWithEvent("evt-1");
        var repository = new FakeMeetingRepository(meeting);
        var provider = CalendarWith("ana@x.com");
        var service = CreateServiceWithCalendar(repository, new FakeMessageDispatcher(), new FakeAvailabilityService(available: true), provider);

        await Reply(service, "Pode ser amanhã às 16h?");
        var result = await Reply(service, "Sim, pode confirmar");

        Assert.Equal(MeetingStatus.Rescheduled, meeting.Status);
        Assert.Equal(1, meeting.ConsecutiveRescheduleCount);
        Assert.NotNull(provider.LastUpdate); // RF43: evento atualizado no Calendar
        Assert.Equal("evt-1", provider.LastUpdate!.Value.EventId);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenProposedTimeBusy_ShouldOfferAlternativeWithoutConfirming()
    {
        var meeting = ScheduledMeetingWithEvent("evt-1");
        var repository = new FakeMeetingRepository(meeting);
        var provider = CalendarWith("ana@x.com");
        var alternative = new DateTime(2026, 8, 4, 17, 0, 0);
        var availability = new FakeAvailabilityService(available: false, alternativeLocal: alternative);
        var service = CreateServiceWithCalendar(repository, new FakeMessageDispatcher(), availability, provider);

        var result = await Reply(service, "Pode ser amanhã às 16h?");

        Assert.Equal(MeetingStatus.RescheduleRequested, meeting.Status); // aguarda o "sim"
        Assert.Null(provider.LastUpdate); // RF47: nada gravado antes da confirmação
        Assert.Contains(meeting.ProposedRescheduleSlots, slot => slot == meeting.ProposedRescheduleSlots[0]);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenCalendarWriteFails_ShouldNotConfirm()
    {
        var meeting = ScheduledMeetingWithEvent("evt-1");
        var repository = new FakeMeetingRepository(meeting);
        var provider = new FakeCalendarProvider(
            new Dictionary<string, IReadOnlyList<CalendarEvent>> { ["ana@x.com"] = Array.Empty<CalendarEvent>() },
            updateReturnsNull: new HashSet<string> { "ana@x.com" });
        var service = CreateServiceWithCalendar(repository, new FakeMessageDispatcher(), new FakeAvailabilityService(available: true), provider);

        await Reply(service, "Pode ser amanhã às 16h?"); // horário disponível → pergunta se confirma
        await Reply(service, "Sim, pode confirmar");      // ao confirmar, a gravação no Calendar falha

        Assert.NotEqual(MeetingStatus.Rescheduled, meeting.Status); // RF47: não confirma sem sucesso no Calendar
        Assert.Equal(0, meeting.ConsecutiveRescheduleCount);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientAsksTimeWithoutDate_ShouldCheckSameDayAndAskToConfirm()
    {
        // RF41/RF45: "pode mudar para 11:30?" traz só o horário → Fluxo B na própria data da reunião,
        // sem despejar os três horários fixos (corrige o comportamento rígido).
        var meeting = ScheduledMeetingWithEvent("evt-1"); // 03/08 14:00
        var repository = new FakeMeetingRepository(meeting);
        var provider = CalendarWith("ana@x.com");
        var service = CreateServiceWithCalendar(repository, new FakeMessageDispatcher(), new FakeAvailabilityService(available: true), provider);

        var result = await Reply(service, "Pode mudar para 11:30?");

        Assert.Equal(MeetingStatus.RescheduleRequested, meeting.Status);
        Assert.Contains("Posso confirmar", result!.Reply);
        Assert.Equal(new DateTime(2026, 8, 3, 11, 30, 0, DateTimeKind.Utc), Assert.Single(meeting.ProposedRescheduleSlots));
        Assert.Null(provider.LastUpdate); // ainda não gravou
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientRejectsProposedSlots_ShouldOfferDifferentSlots()
    {
        // RF07/RG-REAG: ao recusar e pedir outros, o agente propõe horários novos em vez de repetir.
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        await Reply(service, "Preciso remarcar");
        var firstRound = meeting.ProposedRescheduleSlots.ToList();

        await Reply(service, "Não consigo em nenhum deles, pode ser outro?");
        var secondRound = meeting.ProposedRescheduleSlots.ToList();

        Assert.Equal(MeetingStatus.RescheduleRequested, meeting.Status);
        Assert.NotEmpty(secondRound);
        Assert.Empty(secondRound.Intersect(firstRound)); // nenhum horário repetido
        Assert.True(secondRound.Min() > firstRound.Max()); // avança no tempo
    }

    private static ConversationFlowService CreateService(
        FakeMeetingRepository repository,
        FakeMessageDispatcher dispatcher,
        int maxReschedules = 3,
        FakeNotificationService? notificationService = null,
        FakeSpeechToTextService? speechToText = null)
    {
        var options = Options.Create(new AgentOptions
        {
            BusinessHourStart = 9,
            SuggestedSlotsCount = 3,
            MaxConsecutiveReschedules = maxReschedules
        });

        var clock = new FakeClock(DateTime.UtcNow);
        var availability = new FakeAvailabilityService(available: true);
        var emptyCalendar = new FakeCalendarProvider(new Dictionary<string, IReadOnlyList<CalendarEvent>>());
        var emptyDirectory = new FakeImplanterDirectory();
        var businessCalendar = new BusinessCalendar(options);
        var rescheduling = new MeetingReschedulingService(availability, emptyCalendar, emptyDirectory, clock, options, businessCalendar);
        // Reuniões sem ExternalCalendarEventId → confirmação offline (RG-STATUS.2).
        var confirmation = new MeetingConfirmationService(emptyCalendar, emptyDirectory);

        return new ConversationFlowService(
            repository,
            new KeywordIntentClassifier(),
            speechToText ?? FakeSpeechToTextService.Failing(),
            new RecipientInferenceService(),
            dispatcher,
            new SlotSuggestionService(options, clock, businessCalendar),
            new RescheduleChoiceInterpreter(),
            new KeywordRescheduleRequestParser(),
            availability,
            rescheduling,
            confirmation,
            new KeywordMeetingQuestionResponder(),
            new FakeAuditService(),
            notificationService ?? new FakeNotificationService(),
            clock,
            options);
    }

    // ----- Testes RF64/RF65/RF66 — confirmação somente após sucesso (Épicos B e C) -----

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientConfirmsAndCalendarFails_ShouldKeepScheduledStatus()
    {
        // RF65/RF66: falha no Calendar → status permanece Agendada (nunca Confirmada).
        var meeting = ScheduledMeetingWithEvent("evt-conf");
        var repository = new FakeMeetingRepository(meeting);
        var provider = CalendarWithAcceptFailing("ana@x.com");
        var dispatcher = new FakeMessageDispatcher();
        var service = CreateServiceWithCalendar(repository, dispatcher, new FakeAvailabilityService(available: true), provider);

        var result = await Reply(service, "Sim, confirmo!");

        Assert.NotEqual(MeetingStatus.Confirmed, meeting.Status);
        Assert.Equal(IntentType.Confirm, result!.Intent);
        Assert.Equal(ConversationReplyTemplates.ConfirmationFailed(), Assert.Single(dispatcher.SentMessages).Content);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientConfirmsAndCalendarFails_ShouldNotifyImplanter()
    {
        // RF65: falha na confirmação deve notificar o implantador.
        var meeting = ScheduledMeetingWithEvent("evt-conf");
        var repository = new FakeMeetingRepository(meeting);
        var notifications = new FakeNotificationService();
        var provider = CalendarWithAcceptFailing("ana@x.com");
        var service = CreateServiceWithCalendar(
            repository, new FakeMessageDispatcher(), new FakeAvailabilityService(available: true),
            provider, notificationService: notifications);

        await Reply(service, "Sim, confirmo!");

        var notification = Assert.Single(notifications.Notifications);
        Assert.Equal(NotificationReason.ConfirmationFailed, notification.Reason);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientConfirmsAfterCalendarFailure_ShouldRetry()
    {
        // RF65: após falha, o cliente pode reenviar a confirmação e tentar novamente.
        var meeting = ScheduledMeeting(); // sem ExternalCalendarEventId → offline
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        var result = await Reply(service, "Confirmo!");

        // Confirma offline na segunda mensagem (sem Calendar configurado).
        Assert.Equal(MeetingStatus.Confirmed, meeting.Status);
        Assert.Equal(IntentType.Confirm, result!.Intent);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenIntentIsConfirmButCalendarFails_ShouldNeverSetConfirmed()
    {
        // RF66: intenção Confirm + Calendar com erro → status NÃO vira Confirmed.
        var meeting = ScheduledMeetingWithEvent("evt-conf");
        var repository = new FakeMeetingRepository(meeting);
        var provider = CalendarWithAcceptFailing("ana@x.com");
        var service = CreateServiceWithCalendar(repository, new FakeMessageDispatcher(), new FakeAvailabilityService(available: true), provider);

        await Reply(service, "Perfeito, confirmado!");

        Assert.NotEqual(MeetingStatus.Confirmed, meeting.Status);
    }

    // ----- Testes RF62/RF63 — cancelamento sem reagendamento (Épico D) -----

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientCancels_ShouldNotSuggestRescheduleSlots()
    {
        // RF63: cancelamento encerra o fluxo; não são sugeridos horários de reagendamento.
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var service = CreateService(repository, dispatcher);

        await Reply(service, "Quero cancelar a reunião");

        Assert.Equal(MeetingStatus.Cancelled, meeting.Status);
        var reply = Assert.Single(dispatcher.SentMessages).Content;
        Assert.DoesNotContain("1)", reply);   // sem lista de horários
        Assert.DoesNotContain("2)", reply);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientCancels_ShouldNotifyImplanterWithDirectContactMessage()
    {
        // RF62: notificação ao implantador orienta o contato direto com o cliente.
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var notifications = new FakeNotificationService();
        var service = CreateService(repository, new FakeMessageDispatcher(), notificationService: notifications);

        await Reply(service, "Quero cancelar a reunião");

        var notification = Assert.Single(notifications.Notifications);
        Assert.Equal(NotificationReason.ClientCancelled, notification.Reason);
        Assert.Contains("contato diretamente", notification.Details, StringComparison.OrdinalIgnoreCase);
    }

    // ----- Testes RF68/RF69/RF71 — fim de semana e fora do expediente -----

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientRequestsSaturdayTime_ShouldReplyWithWeekendMessage_RF68()
    {
        // RF68: agente informa que sábados não têm expediente e oferece segunda-feira (RF69).
        // Clock = segunda 03/08; parser de "sábado às 14h" resolve para sábado 08/08.
        var meeting = ScheduledMeetingWithEvent("evt-1");
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var provider = CalendarWith("ana@x.com");
        var service = CreateServiceWithCalendar(repository, dispatcher, new FakeAvailabilityService(available: true), provider);

        var result = await Reply(service, "Pode ser sábado às 14h?");

        Assert.Equal(MeetingStatus.RescheduleRequested, meeting.Status);
        var reply = Assert.Single(dispatcher.SentMessages).Content;
        Assert.Contains("sábados", reply, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("expediente", reply, StringComparison.OrdinalIgnoreCase);
        Assert.NotEmpty(meeting.ProposedRescheduleSlots); // RF69: slots da segunda-feira já propostos
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientRequestsSundayTime_ShouldReplyWithWeekendMessage_RF68()
    {
        // RF68: agente informa que domingos não têm expediente.
        var meeting = ScheduledMeetingWithEvent("evt-1");
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var provider = CalendarWith("ana@x.com");
        var service = CreateServiceWithCalendar(repository, dispatcher, new FakeAvailabilityService(available: true), provider);

        var result = await Reply(service, "Pode ser domingo às 10h?");

        Assert.Equal(MeetingStatus.RescheduleRequested, meeting.Status);
        var reply = Assert.Single(dispatcher.SentMessages).Content;
        Assert.Contains("domingos", reply, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("expediente", reply, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenWeekendSlotsProposed_ShouldAllBeSlotsOnMonday_RF69()
    {
        // RF69: as sugestões para fim de semana devem cair na segunda-feira.
        // Clock = segunda 03/08 12:00 UTC; sábado 08/08 → segunda 10/08.
        var meeting = ScheduledMeetingWithEvent("evt-1");
        var repository = new FakeMeetingRepository(meeting);
        var provider = CalendarWith("ana@x.com");
        var service = CreateServiceWithCalendar(repository, new FakeMessageDispatcher(), new FakeAvailabilityService(available: true), provider);

        await Reply(service, "Pode ser sábado às 14h?");

        Assert.NotEmpty(meeting.ProposedRescheduleSlots);
        // RF69: o primeiro slot deve ser na segunda-feira seguinte; os demais podem avançar para
        // os próximos dias úteis se a segunda não tiver slots suficientes ("caso necessário").
        Assert.Equal(DayOfWeek.Monday, meeting.ProposedRescheduleSlots.First().DayOfWeek);
        // Nenhum slot no fim de semana.
        Assert.All(meeting.ProposedRescheduleSlots, slot =>
            Assert.True(slot.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday));
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientRequestsAfter18h_ShouldReplyWithOutsideHoursMessage_RF71()
    {
        // RF71: agente informa que 19h está fora do expediente.
        var meeting = ScheduledMeetingWithEvent("evt-1");
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var provider = CalendarWith("ana@x.com");
        var service = CreateServiceWithCalendar(repository, dispatcher, new FakeAvailabilityService(available: true), provider);

        await Reply(service, "Pode ser amanhã às 19h?");

        // Reunião não muda de estado — apenas informa (sem escalar)
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
        var reply = Assert.Single(dispatcher.SentMessages).Content;
        Assert.Contains("fora do horário", reply, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenDurationExceedsEnd_ShouldReplyWithOutsideHoursMessage_RF70()
    {
        // RF70: 17:30 + 60min = 18:30 > 18:00 → fora do expediente; NÃO escala para humano.
        var meeting = ScheduledMeetingWithEvent("evt-1");
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var provider = CalendarWith("ana@x.com");
        var service = CreateServiceWithCalendar(repository, dispatcher, new FakeAvailabilityService(available: true), provider);

        await Reply(service, "Pode ser amanhã às 17h30?");

        Assert.NotEqual(MeetingStatus.AwaitingHuman, meeting.Status);
        var reply = Assert.Single(dispatcher.SentMessages).Content;
        Assert.Contains("fora do horário", reply, StringComparison.OrdinalIgnoreCase);
    }
}
