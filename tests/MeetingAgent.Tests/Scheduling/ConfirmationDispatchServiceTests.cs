using MeetingAgent.Application.AI;
using MeetingAgent.Application.Scheduling;
using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Tests.Calendar.Fakes;
using MeetingAgent.Tests.Common;
using MeetingAgent.Tests.Messaging.Fakes;

namespace MeetingAgent.Tests.Scheduling;

public sealed class ConfirmationDispatchServiceTests
{
    private static readonly DateTime Now = new(2026, 8, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Tomorrow14h = new(2026, 8, 2, 14, 0, 0, DateTimeKind.Utc);

    private static ConfirmationDispatchService CreateService(FakeMeetingRepository repository)
        => new(
            repository,
            new TemplateMessageGenerator(),
            new RecipientInferenceService(),
            new FakeMessageDispatcher(),
            new FakeMeetingCalendarRefresher(),
            new FakeClock(Now));

    [Fact]
    public async Task DispatchForTomorrowAsync_WhenMeetingHasPhone_ShouldSendWhatsAppConfirmation()
    {
        var meeting = ScheduledMeeting(new Client("João", "XPTO", null, "+5511999990001"), Tomorrow14h);
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository);

        var dispatched = await service.DispatchForTomorrowAsync();

        Assert.Equal(1, dispatched);
        Assert.Equal(MeetingStatus.ConfirmationSent, meeting.Status);

        var message = Assert.Single(meeting.Conversation!.Messages);
        Assert.Equal(MessageChannel.WhatsApp, message.Channel);
        Assert.Equal(MessageDirection.Outbound, message.Direction);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task DispatchForTomorrowAsync_WhenMeetingHasNoPhone_ShouldUseEmailChannel()
    {
        var meeting = ScheduledMeeting(new Client(null, "ACME", "financeiro@acme.com", null), Tomorrow14h);
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository);

        await service.DispatchForTomorrowAsync();

        var message = Assert.Single(meeting.Conversation!.Messages);
        Assert.Equal(MessageChannel.Email, message.Channel);
    }

    [Fact]
    public async Task DispatchForTomorrowAsync_WhenMeetingIsNotForTomorrow_ShouldSkip()
    {
        var todayMeeting = ScheduledMeeting(new Client("João", "XPTO", null, "+5511999990001"), Now.AddHours(2));
        var repository = new FakeMeetingRepository(todayMeeting);
        var service = CreateService(repository);

        var dispatched = await service.DispatchForTomorrowAsync();

        Assert.Equal(0, dispatched);
        Assert.Equal(MeetingStatus.Scheduled, todayMeeting.Status);
    }

    [Fact]
    public async Task DispatchForMeetingAsync_WhenInvoked_ShouldSendManualConfirmationAndPersist()
    {
        var meeting = ScheduledMeeting(new Client("João", "XPTO", null, "+5511999990001"), Tomorrow14h);
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository);

        var result = await service.DispatchForMeetingAsync(meeting.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(MeetingStatus.ConfirmationSent, meeting.Status);

        var message = Assert.Single(meeting.Conversation!.Messages);
        Assert.Equal(MessageKind.ManualConfirmation, message.Kind);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task DispatchForMeetingAsync_WhenMeetingIsCancelled_ShouldFail()
    {
        var meeting = ScheduledMeeting(new Client("João", "XPTO", null, "+5511999990001"), Tomorrow14h);
        meeting.Cancel();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository);

        var result = await service.DispatchForMeetingAsync(meeting.Id);

        Assert.False(result.IsSuccess);
        Assert.Equal(MeetingStatus.Cancelled, meeting.Status);
    }

    private static Meeting ScheduledMeeting(Client client, DateTime scheduledAtUtc)
        => new("ana-id", "Ana", client, "Implantação", scheduledAtUtc);
}
