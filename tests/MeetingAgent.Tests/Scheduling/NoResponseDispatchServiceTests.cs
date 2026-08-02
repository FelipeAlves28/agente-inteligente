using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Scheduling;
using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Domain.Notifications;
using MeetingAgent.Tests.Calendar.Fakes;
using MeetingAgent.Tests.Common;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Scheduling;

public sealed class NoResponseDispatchServiceTests
{
    private const int TimeoutHours = 4;

    [Fact]
    public async Task DispatchNoResponsesAsync_WhenNoInteractionBeyondTimeout_ShouldMarkNoResponseAndNotify()
    {
        var meeting = ConfirmationSentMeeting();
        var lastInteraction = meeting.Conversation!.LastInteractionAtUtc;
        var now = lastInteraction.AddHours(TimeoutHours + 1); // fora da janela

        var repository = new FakeMeetingRepository(meeting);
        var notifications = new FakeNotificationService();
        var service = BuildService(repository, notifications, now);

        var flagged = await service.DispatchNoResponsesAsync();

        Assert.Equal(1, flagged);
        Assert.Equal(MeetingStatus.NoResponse, meeting.Status);
        Assert.Equal(1, repository.SaveChangesCallCount);
        var notification = Assert.Single(notifications.Notifications);
        Assert.Equal(NotificationReason.ClientNoResponse, notification.Reason);
    }

    [Fact]
    public async Task DispatchNoResponsesAsync_WhenInteractionWithinTimeout_ShouldNotMark()
    {
        var meeting = ConfirmationSentMeeting();
        var lastInteraction = meeting.Conversation!.LastInteractionAtUtc;
        var now = lastInteraction.AddHours(TimeoutHours - 1); // dentro da janela

        var repository = new FakeMeetingRepository(meeting);
        var notifications = new FakeNotificationService();
        var service = BuildService(repository, notifications, now);

        var flagged = await service.DispatchNoResponsesAsync();

        Assert.Equal(0, flagged);
        Assert.Equal(MeetingStatus.ConfirmationSent, meeting.Status);
        Assert.Empty(notifications.Notifications);
    }

    [Fact]
    public async Task DispatchNoResponsesAsync_WhenMeetingAlreadyConfirmed_ShouldNotMark()
    {
        var meeting = ConfirmationSentMeeting();
        meeting.Confirm();
        var now = meeting.Conversation!.LastInteractionAtUtc.AddHours(TimeoutHours + 1);

        var repository = new FakeMeetingRepository(meeting);
        var service = BuildService(repository, new FakeNotificationService(), now);

        var flagged = await service.DispatchNoResponsesAsync();

        Assert.Equal(0, flagged);
        Assert.Equal(MeetingStatus.Confirmed, meeting.Status);
    }

    private static Meeting ConfirmationSentMeeting()
    {
        var meeting = new Meeting(
            "ana-id",
            "Ana",
            new Client("João", "XPTO", null, "+5511999990001"),
            "Implantação",
            DateTime.UtcNow.AddDays(5));

        var conversation = meeting.StartConversation(MessageChannel.WhatsApp);
        conversation.AddOutboundMessage("Podemos confirmar sua reunião?", "Confirmação enviada");
        meeting.MarkConfirmationSent();

        return meeting;
    }

    private static NoResponseDispatchService BuildService(
        FakeMeetingRepository repository,
        FakeNotificationService notifications,
        DateTime now)
    {
        var options = Options.Create(new AgentOptions { NoResponseTimeoutHours = TimeoutHours });
        return new NoResponseDispatchService(repository, notifications, new FakeClock(now), options);
    }
}
