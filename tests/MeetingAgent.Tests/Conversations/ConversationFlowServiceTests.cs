using MeetingAgent.Application.AI;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Conversations;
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

    [Fact]
    public async Task ProcessClientReplyAsync_WhenClientConfirms_ShouldConfirmMeetingAndReply()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var service = CreateService(repository, dispatcher);

        var result = await service.ProcessClientReplyAsync(meeting.Id, "Sim, pode confirmar!");

        Assert.Equal(IntentType.Confirm, result.Intent);
        Assert.Equal(MeetingStatus.Confirmed, meeting.Status);
        Assert.Single(dispatcher.SentMessages);
        Assert.Equal(2, meeting.Conversation!.Messages.Count); // inbound + resposta
        Assert.Equal(MessageDirection.Inbound, meeting.Conversation!.Messages.First().Direction);
        Assert.Equal(IntentType.Confirm, meeting.Conversation!.Messages.First().DetectedIntent);
    }

    [Fact]
    public async Task ProcessClientReplyAsync_WhenClientCancels_ShouldCancelMeeting()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        var result = await service.ProcessClientReplyAsync(meeting.Id, "Quero cancelar a reunião");

        Assert.Equal(MeetingStatus.Cancelled, meeting.Status);
        Assert.Equal(IntentType.Cancel, result.Intent);
    }

    [Fact]
    public async Task ProcessClientReplyAsync_WhenClientAsksToReschedule_ShouldProposeSlots()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        var result = await service.ProcessClientReplyAsync(meeting.Id, "Preciso remarcar");

        Assert.Equal(MeetingStatus.RescheduleRequested, meeting.Status);
        Assert.NotEmpty(meeting.ProposedRescheduleSlots);
        Assert.Equal(0, meeting.ConsecutiveRescheduleCount);
    }

    [Fact]
    public async Task ProcessClientReplyAsync_WhenClientPicksSlot_ShouldConfirmReschedule()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        await service.ProcessClientReplyAsync(meeting.Id, "Preciso remarcar");
        var proposed = meeting.ProposedRescheduleSlots.ToList();

        var result = await service.ProcessClientReplyAsync(meeting.Id, "Pode ser a opção 1");

        Assert.Equal(MeetingStatus.Rescheduled, meeting.Status);
        Assert.Equal(proposed[0], meeting.ScheduledAtUtc);
        Assert.Equal(1, meeting.ConsecutiveRescheduleCount);
        Assert.Empty(meeting.ProposedRescheduleSlots);
        Assert.Equal(MeetingStatus.Rescheduled, result.Status);
    }

    [Fact]
    public async Task ProcessClientReplyAsync_WhenRescheduleLimitReached_ShouldEscalateToHuman()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher(), maxReschedules: 1);

        await service.ProcessClientReplyAsync(meeting.Id, "Preciso remarcar");
        await service.ProcessClientReplyAsync(meeting.Id, "Pode ser a opção 1");

        var result = await service.ProcessClientReplyAsync(meeting.Id, "Preciso remarcar de novo");

        Assert.Equal(MeetingStatus.AwaitingHuman, meeting.Status);
        Assert.Equal(IntentType.Reschedule, result.Intent);
    }

    [Fact]
    public async Task ProcessClientReplyAsync_WhenClientCancels_ShouldNotifyImplanter()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var notifications = new FakeNotificationService();
        var service = CreateService(repository, new FakeMessageDispatcher(), notificationService: notifications);

        await service.ProcessClientReplyAsync(meeting.Id, "Quero cancelar a reunião");

        var notification = Assert.Single(notifications.Notifications);
        Assert.Equal(NotificationReason.ClientCancelled, notification.Reason);
        Assert.Equal("ana-id", notification.ImplanterUserId);
    }

    [Fact]
    public async Task ProcessClientReplyAsync_WhenEscalatedToHuman_ShouldNotifyImplanter()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var notifications = new FakeNotificationService();
        var service = CreateService(repository, new FakeMessageDispatcher(), maxReschedules: 1, notificationService: notifications);

        await service.ProcessClientReplyAsync(meeting.Id, "Preciso remarcar");
        await service.ProcessClientReplyAsync(meeting.Id, "Pode ser a opção 1");
        await service.ProcessClientReplyAsync(meeting.Id, "Preciso remarcar de novo");

        Assert.Contains(notifications.Notifications, n => n.Reason == NotificationReason.EscalatedToHuman);
    }

    [Fact]
    public async Task ProcessClientReplyAsync_WhenMessageNotUnderstood_ShouldAskForClarification()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        var result = await service.ProcessClientReplyAsync(meeting.Id, "asdfgh");

        Assert.Equal(IntentType.NotUnderstood, result.Intent);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
    }

    [Fact]
    public async Task ProcessClientReplyAsync_WhenClientGreets_ShouldReplyWithoutChangingState()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var dispatcher = new FakeMessageDispatcher();
        var service = CreateService(repository, dispatcher);

        var result = await service.ProcessClientReplyAsync(meeting.Id, "Oiee 😊");

        Assert.Equal(IntentType.Greeting, result.Intent);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
        Assert.Single(dispatcher.SentMessages);
    }

    [Fact]
    public async Task ProcessClientReplyAsync_WhenGreetingThenQuestion_ShouldKeepContext()
    {
        var meeting = DetailedMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        await service.ProcessClientReplyAsync(meeting.Id, "Oi");
        var result = await service.ProcessClientReplyAsync(meeting.Id, "Qual o horário da reunião mesmo?");

        Assert.Equal(IntentType.Question, result.Intent);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
        Assert.Contains("14:00", result.Reply);
    }

    [Fact]
    public async Task ProcessClientReplyAsync_WhenClientAsksForLink_ShouldAnswerFromContext()
    {
        var meeting = DetailedMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        var result = await service.ProcessClientReplyAsync(meeting.Id, "Me manda o link da reunião?");

        Assert.Equal(IntentType.Question, result.Intent);
        Assert.Contains("https://meet.google.com/abc-defg", result.Reply);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
    }

    [Fact]
    public async Task ProcessInboundReplyAsync_WhenPhoneMatchesActiveMeeting_ShouldProcessReply()
    {
        var meeting = ScheduledMeeting();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, new FakeMessageDispatcher());

        // A Meta entrega o telefone sem o "+" do cadastro; a resolução casa pelos dígitos.
        var result = await service.ProcessInboundReplyAsync(MessageChannel.WhatsApp, "5511999990001", "Sim, confirmo!");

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

    private static ConversationFlowService CreateService(
        FakeMeetingRepository repository,
        FakeMessageDispatcher dispatcher,
        int maxReschedules = 3,
        FakeNotificationService? notificationService = null)
    {
        var options = Options.Create(new AgentOptions
        {
            BusinessHourStart = 9,
            SuggestedSlotsCount = 3,
            MaxConsecutiveReschedules = maxReschedules
        });

        return new ConversationFlowService(
            repository,
            new KeywordIntentClassifier(),
            new RecipientInferenceService(),
            dispatcher,
            new SlotSuggestionService(options),
            new RescheduleChoiceInterpreter(),
            new KeywordMeetingQuestionResponder(),
            new FakeAuditService(),
            notificationService ?? new FakeNotificationService(),
            options);
    }
}
