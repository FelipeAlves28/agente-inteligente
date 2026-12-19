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

/// <summary>
/// Gate da rotina diária (RG-CONF.2) e consistência de fuso (RNF21). A rotina decide por hora e dia
/// no horário local da operação, nunca em UTC.
/// </summary>
public sealed class MeetingSchedulerHostedServiceTests
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    // 2026-08-05 é quarta-feira; 12:00 UTC = 09:00 em São Paulo (UTC-3).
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
        // 09:00 UTC é 06:00 em São Paulo: usar UTC diretamente dispararia a rotina fora do expediente (RNF21).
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
    [InlineData(2026, 8, 8)] // sábado
    [InlineData(2026, 8, 9)] // domingo
    public async Task Tick_WhenWeekendAtBusinessHourStart_ShouldNotRunDailyRoutine(int year, int month, int day)
    {
        var run = await RunFirstTickAsync(new DateTime(year, month, day, 12, 0, 0, DateTimeKind.Utc));

        Assert.Equal(0, run.Sync.Calls);
        Assert.Equal(0, run.Confirmations.NextBusinessDayCalls);
    }

    [Fact]
    public async Task Tick_WhenFridayAtBusinessHourStart_ShouldRunDailyRoutine()
    {
        // RF73/RF75: a sexta executa a rotina (cuja janela alcança a segunda seguinte).
        var run = await RunFirstTickAsync(new DateTime(2026, 8, 7, 12, 0, 0, DateTimeKind.Utc));

        Assert.Equal(1, run.Sync.Calls);
        Assert.Equal(1, run.Confirmations.NextBusinessDayCalls);
    }

    [Theory]
    [InlineData(2026, 8, 5, 15)] // quarta, fora da hora da rotina diária
    [InlineData(2026, 8, 8, 12)] // sábado
    public async Task Tick_WhenOutsideDailyRoutineWindow_ShouldStillDispatchRemindersAndNoResponses(int year, int month, int day, int hour)
    {
        // RF14/RF11: lembretes e "sem resposta" rodam a cada ciclo, independentemente do gate da rotina diária.
        var run = await RunFirstTickAsync(new DateTime(year, month, day, hour, 0, 0, DateTimeKind.Utc));

        Assert.Equal(1, run.Reminders.DueRemindersCalls);
        Assert.Equal(1, run.NoResponses.Calls);
    }

    // O primeiro ciclo roda em segundo plano e o próximo só ocorre após o intervalo mínimo de 30 s.
    // StopAsync cancela o timer e aguarda o término do ExecuteAsync, o que só acontece depois que o
    // ciclo em andamento termina; assim as asserções leem o resultado completo do primeiro ciclo.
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
