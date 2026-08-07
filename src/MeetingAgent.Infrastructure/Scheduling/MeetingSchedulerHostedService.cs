using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Calendar;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Common.Time;
using MeetingAgent.Application.Scheduling;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Infrastructure.Scheduling;

/// <summary>
/// Executa periodicamente a rotina do agente: lembretes a cada tick (RF14) e,
/// no horário comercial de um dia útil, a rotina de sincronização + confirmação
/// pelo próximo dia útil (RF01/RF02/RF72–RF75/RG-CONF).
/// </summary>
public sealed class MeetingSchedulerHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MeetingSchedulerHostedService> _logger;
    private readonly AgentOptions _options;
    private DateOnly? _lastDailyRun;

    public MeetingSchedulerHostedService(
        IServiceScopeFactory scopeFactory,
        ILogger<MeetingSchedulerHostedService> logger,
        IOptions<AgentOptions> options)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(30, _options.SchedulerPollSeconds));
        using var timer = new PeriodicTimer(interval);

        do
        {
            try
            {
                await RunTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Falha ao executar o ciclo do scheduler.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunTickAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var provider = scope.ServiceProvider;

        var reminders = provider.GetRequiredService<IReminderDispatchService>();
        var sentReminders = await reminders.DispatchDueRemindersAsync(cancellationToken);
        if (sentReminders > 0)
            _logger.LogInformation("{Count} lembrete(s) enviados.", sentReminders);

        var noResponses = provider.GetRequiredService<INoResponseDispatchService>();
        var flaggedNoResponse = await noResponses.DispatchNoResponsesAsync(cancellationToken);
        if (flaggedNoResponse > 0)
            _logger.LogInformation("{Count} reunião(ões) marcadas como sem resposta.", flaggedNoResponse);

        // RNF21: hora e data calculadas em horário local (não UTC).
        var clock = provider.GetRequiredService<IClock>();
        var localNow = clock.LocalNow;
        var today = DateOnly.FromDateTime(localNow);

        if (localNow.Hour != _options.BusinessHourStart || _lastDailyRun == today)
            return;

        // RG-CONF.2: rotina diária somente em dias úteis; segundas já foram tratadas na sexta (RF73).
        var businessCalendar = provider.GetRequiredService<IBusinessCalendar>();
        if (!businessCalendar.IsBusinessDay(today))
            return;

        _lastDailyRun = today;
        await RunDailyRoutineAsync(provider, cancellationToken);
    }

    private async Task RunDailyRoutineAsync(IServiceProvider provider, CancellationToken cancellationToken)
    {
        var sync = provider.GetRequiredService<ICalendarSyncService>();
        var syncResult = await sync.SyncNextBusinessDayAsync(cancellationToken);

        var confirmations = provider.GetRequiredService<IConfirmationDispatchService>();
        var dispatched = await confirmations.DispatchForNextBusinessDayAsync(cancellationToken);

        _logger.LogInformation(
            "Rotina executada. Sincronizadas (criadas {Created}, atualizadas {Updated}); confirmações {Dispatched}.",
            syncResult.Created,
            syncResult.Updated,
            dispatched);
    }
}
