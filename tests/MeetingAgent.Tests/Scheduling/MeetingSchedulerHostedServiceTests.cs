using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Calendar;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Common.Time;
using MeetingAgent.Application.Scheduling;
using MeetingAgent.Infrastructure.Scheduling;
using MeetingAgent.Tests.Common;
using MeetingAgent.Tests.Scheduling.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Scheduling;

public sealed class MeetingSchedulerHostedServiceTests
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    private static readonly DateTime WednesdayNineLocal = new(2026, 8, 5, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Tick_WhenBusinessDayAtBusinessHourStartInLocalTime_ShouldRunDailyRoutine()
    {
        var run = await RunFirstTickAsync(WednesdayNineLocal);

        Assert.Equal(1, run.Sync.Calls);
        Assert.Equal(1, run.Confirmations.NextBusinessDayCalls);
    }

    [Fact]
    public async Task Tick_WhenUtcHourMatchesButLocalHourDoesNot_ShouldNotRunDailyRoutine()
    {
        var run = await RunFirstTickAsync(new DateTime(2026, 8, 5, 9, 0, 0, DateTimeKind.Utc));

        Assert.Equal(0, run.Sync.Calls);
        Assert.Equal(0, run.Confirmations.NextBusinessDayCalls);
    }

    [Fact]
    public async Task Tick_WhenLocalHourIsAfterBusinessHourStart_ShouldNotRunDailyRoutine()
    {
        var run = await RunFirstTickAsync(WednesdayNineLocal.AddHours(1));

        Assert.Equal(0, run.Sync.Calls);
        Assert.Equal(0, run.Confirmations.NextBusinessDayCalls);
    }

    [Theory]
    [InlineData(2026, 8, 8)]
    [InlineData(2026, 8, 9)]
    public async Task Tick_WhenWeekendAtBusinessHourStart_ShouldNotRunDailyRoutine(int year, int month, int day)
    {
        var run = await RunFirstTickAsync(new DateTime(year, month, day, 12, 0, 0, DateTimeKind.Utc));

        Assert.Equal(0, run.Sync.Calls);
        Assert.Equal(0, run.Confirmations.NextBusinessDayCalls);
    }

    [Fact]
    public async Task Tick_WhenFridayAtBusinessHourStart_ShouldRunDailyRoutine()
    {
        var run = await RunFirstTickAsync(new DateTime(2026, 8, 7, 12, 0, 0, DateTimeKind.Utc));

        Assert.Equal(1, run.Sync.Calls);
        Assert.Equal(1, run.Confirmations.NextBusinessDayCalls);
    }

    [Theory]
    [InlineData(2026, 8, 5, 15)]
    [InlineData(2026, 8, 8, 12)]
    public async Task Tick_WhenOutsideDailyRoutineWindow_ShouldStillDispatchRemindersAndNoResponses(int year, int month, int day, int hour)
    {
        var run = await RunFirstTickAsync(new DateTime(year, month, day, hour, 0, 0, DateTimeKind.Utc));

        Assert.Equal(1, run.Reminders.DueRemindersCalls);
        Assert.Equal(1, run.NoResponses.Calls);
    }

    private static async Task<SchedulerRun> RunFirstTickAsync(DateTime utcNow)
    {
        var agentOptions = Options.Create(new AgentOptions { BusinessHourStart = 9, SchedulerPollSeconds = 60 });
        var run = new SchedulerRun();

        var services = new ServiceCollection();
        services.AddSingleton<IClock>(new FakeClock(utcNow, SaoPaulo));
        services.AddSingleton<IReminderDispatchService>(run.Reminders);
        services.AddSingleton<INoResponseDispatchService>(run.NoResponses);
        services.AddSingleton<ICalendarSyncService>(run.Sync);
        services.AddSingleton<IConfirmationDispatchService>(run.Confirmations);
        services.AddSingleton<IBusinessCalendar>(new BusinessCalendar(agentOptions));
        using var provider = services.BuildServiceProvider();

        var hostedService = new MeetingSchedulerHostedService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<MeetingSchedulerHostedService>.Instance,
            agentOptions);

        await hostedService.StartAsync(CancellationToken.None);
        await run.Reminders.FirstCall.WaitAsync(TimeSpan.FromSeconds(10));
        await hostedService.StopAsync(CancellationToken.None);

        return run;
    }

    private sealed class SchedulerRun
    {
        public FakeReminderDispatchService Reminders { get; } = new();
        public FakeNoResponseDispatchService NoResponses { get; } = new();
        public FakeCalendarSyncService Sync { get; } = new();
        public FakeConfirmationDispatchService Confirmations { get; } = new();
    }
}
