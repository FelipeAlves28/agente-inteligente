using MeetingAgent.Application.AI;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Common.Time;
using MeetingAgent.Application.Scheduling;
using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Tests.Calendar.Fakes;
using MeetingAgent.Tests.Common;
using MeetingAgent.Tests.Messaging.Fakes;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Scheduling;

public sealed class ConfirmationDispatchServiceTests
{
    // Quarta-feira 05/08/2026 → próximo dia útil = quinta 06/08 (RF72)
    private static readonly DateTime NowWednesday = new(2026, 8, 5, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ThursdayMeeting = new(2026, 8, 6, 14, 0, 0, DateTimeKind.Utc);

    // Sexta-feira 07/08/2026 → próximo dia útil = segunda 10/08 (RF73)
    private static readonly DateTime NowFriday = new(2026, 8, 7, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime MondayMeeting = new(2026, 8, 10, 14, 0, 0, DateTimeKind.Utc);

    private static readonly IOptions<AgentOptions> DefaultOptions =
        Options.Create(new AgentOptions());

    private static ConfirmationDispatchService CreateService(FakeMeetingRepository repository, DateTime now)
    {
        var clock = new FakeClock(now);
        return new ConfirmationDispatchService(
            repository,
            new TemplateMessageGenerator(),
            new RecipientInferenceService(),
            new FakeMessageDispatcher(),
            new FakeMeetingCalendarRefresher(),
            clock,
            new BusinessCalendar(DefaultOptions));
    }

    [Fact]
    public async Task DispatchForNextBusinessDayAsync_WhenMeetingHasPhone_ShouldSendWhatsAppConfirmation()
    {
        var meeting = ScheduledMeeting(new Client("João", "XPTO", null, "+5511999990001"), ThursdayMeeting);
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, NowWednesday);

        var dispatched = await service.DispatchForNextBusinessDayAsync();

        Assert.Equal(1, dispatched);
        Assert.Equal(MeetingStatus.ConfirmationSent, meeting.Status);

        var message = Assert.Single(meeting.Conversation!.Messages);
        Assert.Equal(MessageChannel.WhatsApp, message.Channel);
        Assert.Equal(MessageDirection.Outbound, message.Direction);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task DispatchForNextBusinessDayAsync_WhenMeetingHasNoPhone_ShouldUseEmailChannel()
    {
        var meeting = ScheduledMeeting(new Client(null, "ACME", "financeiro@acme.com", null), ThursdayMeeting);
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, NowWednesday);

        await service.DispatchForNextBusinessDayAsync();

        var message = Assert.Single(meeting.Conversation!.Messages);
        Assert.Equal(MessageChannel.Email, message.Channel);
    }

    [Fact]
    public async Task DispatchForNextBusinessDayAsync_WhenMeetingIsNotForNextBusinessDay_ShouldSkip()
    {
        // Reunião é hoje (mesma janela), não na quinta
        var todayMeeting = ScheduledMeeting(new Client("João", "XPTO", null, "+5511999990001"), NowWednesday.AddHours(2));
        var repository = new FakeMeetingRepository(todayMeeting);
        var service = CreateService(repository, NowWednesday);

        var dispatched = await service.DispatchForNextBusinessDayAsync();

        Assert.Equal(0, dispatched);
        Assert.Equal(MeetingStatus.Scheduled, todayMeeting.Status);
    }

    [Fact]
    public async Task DispatchForNextBusinessDayAsync_WhenFriday_ShouldDispatchMondayMeeting_RF73()
    {
        // RF73: na sexta a confirmação deve ser enviada para reuniões de segunda-feira
        var meeting = ScheduledMeeting(new Client("João", "XPTO", null, "+5511999990001"), MondayMeeting);
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, NowFriday);

        var dispatched = await service.DispatchForNextBusinessDayAsync();

        Assert.Equal(1, dispatched);
        Assert.Equal(MeetingStatus.ConfirmationSent, meeting.Status);
    }

    [Fact]
    public async Task DispatchForNextBusinessDayAsync_WhenFriday_ShouldNotDispatchSundayMeeting()
    {
        // Domingo não é dia útil; o próximo dia útil da sexta é segunda, não domingo
        var sundayMeeting = ScheduledMeeting(
            new Client("João", "XPTO", null, "+5511999990001"),
            new DateTime(2026, 8, 9, 14, 0, 0, DateTimeKind.Utc)); // domingo 09/08
        var repository = new FakeMeetingRepository(sundayMeeting);
        var service = CreateService(repository, NowFriday);

        var dispatched = await service.DispatchForNextBusinessDayAsync();

        Assert.Equal(0, dispatched);
    }

    [Fact]
    public async Task DispatchForMeetingAsync_WhenInvoked_ShouldSendManualConfirmationAndPersist()
    {
        var meeting = ScheduledMeeting(new Client("João", "XPTO", null, "+5511999990001"), ThursdayMeeting);
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, NowWednesday);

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
        var meeting = ScheduledMeeting(new Client("João", "XPTO", null, "+5511999990001"), ThursdayMeeting);
        meeting.Cancel();
        var repository = new FakeMeetingRepository(meeting);
        var service = CreateService(repository, NowWednesday);

        var result = await service.DispatchForMeetingAsync(meeting.Id);

        Assert.False(result.IsSuccess);
        Assert.Equal(MeetingStatus.Cancelled, meeting.Status);
    }

    private static Meeting ScheduledMeeting(Client client, DateTime scheduledAtUtc)
        => new("ana-id", "Ana", client, "Implantação", scheduledAtUtc);
}
