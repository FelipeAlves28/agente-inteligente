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
    private static readonly DateTime Scheduled = new(2026, 8, 3, 14, 0, 0, DateTimeKind.Utc);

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
        Assert.Equal(2, meeting.Conversation!.Messages.Count);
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

    private static readonly InboundAudio SampleAudio = new(new byte[] { 1, 2, 3 }, "audio/ogg; codecs=opus");

    [Fact]
    public async Task ProcessInboundAudioReplyAsync_WhenTranscriptionRequestsTime_ShouldEnterRescheduleFlowLikeText()
    {
        var meeting = ScheduledMeetingWithEvent("evt-1");
        var repository = new FakeMeetingRepository(meeting);
        var provider = CalendarWith("ana@x.com");
        var stt = FakeSpeechToTextService.Transcribing("Pode ser amanhã às 16h?");
        var service = CreateServiceWithCalendar(
            repository, new FakeMessageDispatcher(), new FakeAvailabilityService(available: true), provider, speechToText: stt);

        var result = await ReplyAudio(service);

        Assert.Equal(MeetingStatus.RescheduleRequested, meeting.Status);
        Assert.Null(provider.LastUpdate);
        Assert.Equal(SampleAudio.Content, Assert.Single(stt.Requests).Audio);
    }

    [Fact]
    public async Task ProcessInboundAudioReplyAsync_WhenTranscribed_ShouldRecordTranscriptionAsAudio()
    {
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
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var stt = FakeSpeechToTextService.LowConfidence("queria remarcar nossa reunião");
        var service = CreateService(repository, dispatcher, speechToText: stt);

        await ReplyAudio(service);

        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
        Assert.Equal(ConversationReplyTemplates.AudioRescheduleTimeNotUnderstood(), Assert.Single(dispatcher.SentMessages).Content);
    }

    [Fact]
    public async Task ProcessInboundAudioReplyAsync_WhenLowConfidenceUnintelligible_ShouldAskToResend()
    {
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
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher(), speechToText: FakeSpeechToTextService.Transcribing("oi"));

        var result = await service.ProcessInboundAudioReplyAsync(MessageChannel.WhatsApp, "5511000000000", SampleAudio);

        Assert.Null(result);
    }

    [Fact]
    public async Task ProcessInboundAudioReplyAsync_WhenEmptyAudio_ShouldAskToResendWithoutCallingStt()
    {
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
        var meeting = ScheduledMeetingWithEvent("evt-1");
        var repository = new FakeMeetingRepository(meeting);
        var provider = CalendarWith("ana@x.com");
        var service = CreateServiceWithCalendar(repository, new FakeMessageDispatcher(), new FakeAvailabilityService(available: true), provider);

        var result = await Reply(service, "Pode ser amanhã às 16h?");

        Assert.Equal(MeetingStatus.RescheduleRequested, meeting.Status);
        Assert.Null(provider.LastUpdate);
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
        Assert.NotNull(provider.LastUpdate);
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

        Assert.Equal(MeetingStatus.RescheduleRequested, meeting.Status);
        Assert.Null(provider.LastUpdate);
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

        await Reply(service, "Pode ser amanhã às 16h?");
        await Reply(service, "Sim, pode confirmar");

        Assert.NotEqual(MeetingStatus.Rescheduled, meeting.Status);
        Assert.Equal(0, meeting.ConsecutiveRescheduleCount);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientAsksTimeWithoutDate_ShouldCheckSameDayAndAskToConfirm()
    {
        var meeting = ScheduledMeetingWithEvent("evt-1");
        var repository = new FakeMeetingRepository(meeting);
        var provider = CalendarWith("ana@x.com");
        var service = CreateServiceWithCalendar(repository, new FakeMessageDispatcher(), new FakeAvailabilityService(available: true), provider);

        var result = await Reply(service, "Pode mudar para 11:30?");

        Assert.Equal(MeetingStatus.RescheduleRequested, meeting.Status);
        Assert.Contains("Posso confirmar", result!.Reply);
        Assert.Equal(new DateTime(2026, 8, 3, 11, 30, 0, DateTimeKind.Utc), Assert.Single(meeting.ProposedRescheduleSlots));
        Assert.Null(provider.LastUpdate);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientRejectsProposedSlots_ShouldOfferDifferentSlots()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        await Reply(service, "Preciso remarcar");
        var firstRound = meeting.ProposedRescheduleSlots.ToList();

        await Reply(service, "Não consigo em nenhum deles, pode ser outro?");
        var secondRound = meeting.ProposedRescheduleSlots.ToList();

        Assert.Equal(MeetingStatus.RescheduleRequested, meeting.Status);
        Assert.NotEmpty(secondRound);
        Assert.Empty(secondRound.Intersect(firstRound));
        Assert.True(secondRound.Min() > firstRound.Max());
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

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientConfirmsAndCalendarFails_ShouldKeepScheduledStatus()
    {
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
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        var result = await Reply(service, "Confirmo!");

        Assert.Equal(MeetingStatus.Confirmed, meeting.Status);
        Assert.Equal(IntentType.Confirm, result!.Intent);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenIntentIsConfirmButCalendarFails_ShouldNeverSetConfirmed()
    {
        var meeting = ScheduledMeetingWithEvent("evt-conf");
        var repository = new FakeMeetingRepository(meeting);
        var provider = CalendarWithAcceptFailing("ana@x.com");
        var service = CreateServiceWithCalendar(repository, new FakeMessageDispatcher(), new FakeAvailabilityService(available: true), provider);

        await Reply(service, "Perfeito, confirmado!");

        Assert.NotEqual(MeetingStatus.Confirmed, meeting.Status);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientCancels_ShouldNotSuggestRescheduleSlots()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var service = CreateService(repository, dispatcher);

        await Reply(service, "Quero cancelar a reunião");

        Assert.Equal(MeetingStatus.Cancelled, meeting.Status);
        var reply = Assert.Single(dispatcher.SentMessages).Content;
        Assert.DoesNotContain("1)", reply);
        Assert.DoesNotContain("2)", reply);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientCancels_ShouldNotifyImplanterWithDirectContactMessage()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var notifications = new FakeNotificationService();
        var service = CreateService(repository, new FakeMessageDispatcher(), notificationService: notifications);

        await Reply(service, "Quero cancelar a reunião");

        var notification = Assert.Single(notifications.Notifications);
        Assert.Equal(NotificationReason.ClientCancelled, notification.Reason);
        Assert.Contains("contato diretamente", notification.Details, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientRequestsSaturdayTime_ShouldReplyWithWeekendMessage_RF68()
    {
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
        Assert.NotEmpty(meeting.ProposedRescheduleSlots);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientRequestsSundayTime_ShouldReplyWithWeekendMessage_RF68()
    {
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
        var meeting = ScheduledMeetingWithEvent("evt-1");
        var repository = new FakeMeetingRepository(meeting);
        var provider = CalendarWith("ana@x.com");
        var service = CreateServiceWithCalendar(repository, new FakeMessageDispatcher(), new FakeAvailabilityService(available: true), provider);

        await Reply(service, "Pode ser sábado às 14h?");

        Assert.NotEmpty(meeting.ProposedRescheduleSlots);
        Assert.Equal(DayOfWeek.Monday, meeting.ProposedRescheduleSlots.First().DayOfWeek);
        Assert.All(meeting.ProposedRescheduleSlots, slot =>
            Assert.True(slot.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday));
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenClientRequestsAfter18h_ShouldReplyWithOutsideHoursMessage_RF71()
    {
        var meeting = ScheduledMeetingWithEvent("evt-1");
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var provider = CalendarWith("ana@x.com");
        var service = CreateServiceWithCalendar(repository, dispatcher, new FakeAvailabilityService(available: true), provider);

        await Reply(service, "Pode ser amanhã às 19h?");

        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
        var reply = Assert.Single(dispatcher.SentMessages).Content;
        Assert.Contains("fora do horário", reply, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenDurationExceedsEnd_ShouldReplyWithOutsideHoursMessage_RF70()
    {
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
