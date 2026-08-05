using MeetingAgent.Application.AI;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Scheduling;
using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Tests.Calendar.Fakes;
using MeetingAgent.Tests.Common;
using MeetingAgent.Tests.Messaging.Fakes;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Scheduling;

public sealed class ReminderDispatchServiceTests
{
    private static readonly DateTime Now = new(2026, 8, 1, 13, 45, 0, DateTimeKind.Utc);

    [Fact]
    public async Task DispatchDueRemindersAsync_WhenConfirmedMeetingIsWithinWindow_ShouldSendReminder()
    {
        var meeting = ConfirmedMeeting(Now.AddMinutes(15), meetingLink: "https://meet.google.com/abc");
        var repository = new FakeMeetingRepository(meeting);
        var service = BuildService(repository);

        var sent = await service.DispatchDueRemindersAsync();

        Assert.Equal(1, sent);
        Assert.True(meeting.ReminderSent);
        Assert.Equal(Now, meeting.ReminderSentAtUtc);
        Assert.Single(meeting.Conversation!.Messages);
    }

    [Fact]
    public async Task DispatchDueRemindersAsync_WhenMeetingIsBeyondWindow_ShouldNotSend()
    {
        var meeting = ConfirmedMeeting(Now.AddHours(3), meetingLink: null);
        var repository = new FakeMeetingRepository(meeting);
        var service = BuildService(repository);

        var sent = await service.DispatchDueRemindersAsync();

        Assert.Equal(0, sent);
        Assert.False(meeting.ReminderSent);
    }

    [Fact]
    public async Task DispatchDueRemindersAsync_WhenReminderAlreadySent_ShouldNotSendAgain()
    {
        var meeting = ConfirmedMeeting(Now.AddMinutes(15), meetingLink: null);
        meeting.MarkReminderSent(Now.AddMinutes(-5));
        var repository = new FakeMeetingRepository(meeting);
        var service = BuildService(repository);

        var sent = await service.DispatchDueRemindersAsync();

        Assert.Equal(0, sent);
    }

    [Fact]
    public async Task DispatchReminderForMeetingAsync_WhenInvoked_ShouldSendReminderRegardlessOfWindow()
    {
        var meeting = ConfirmedMeeting(Now.AddHours(5), meetingLink: "https://meet.google.com/abc");
        var repository = new FakeMeetingRepository(meeting);
        var service = BuildService(repository);

        var result = await service.DispatchReminderForMeetingAsync(meeting.Id);

        Assert.True(result.IsSuccess);
        Assert.True(meeting.ReminderSent);

        var message = Assert.Single(meeting.Conversation!.Messages);
        Assert.Equal(MessageKind.Reminder, message.Kind);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task DispatchReminderForMeetingAsync_WhenMeetingIsCancelled_ShouldFail()
    {
        var meeting = ConfirmedMeeting(Now.AddHours(5), meetingLink: null);
        meeting.Cancel();
        var repository = new FakeMeetingRepository(meeting);
        var service = BuildService(repository);

        var result = await service.DispatchReminderForMeetingAsync(meeting.Id);

        Assert.False(result.IsSuccess);
    }

    private static ReminderDispatchService BuildService(FakeMeetingRepository repository)
    {
        var options = Options.Create(new AgentOptions { ReminderMinutesBefore = 30 });
        return new ReminderDispatchService(
            repository,
            new RecipientInferenceService(),
            new FakeMessageDispatcher(),
            new FakeMeetingCalendarRefresher(),
            new FakeClock(Now),
            options);
    }

    private static Meeting ConfirmedMeeting(DateTime scheduledAtUtc, string? meetingLink)
    {
        var meeting = new Meeting(
            "ana-id",
            "Ana",
            new Client("João", "XPTO", null, "+5511999990001"),
            "Implantação",
            scheduledAtUtc,
            meetingLink: meetingLink);

        meeting.Confirm();
        return meeting;
    }
}
