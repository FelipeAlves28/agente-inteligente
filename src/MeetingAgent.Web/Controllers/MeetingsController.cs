using System.Security.Claims;
using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Calendar;
using MeetingAgent.Application.Conversations;
using MeetingAgent.Application.Meetings;
using MeetingAgent.Application.Scheduling;
using MeetingAgent.Domain.Auditing;
using MeetingAgent.Domain.Identity;
using MeetingAgent.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetingAgent.Web.Controllers;

[Authorize]
public sealed class MeetingsController : Controller
{
    private readonly IMeetingAppService _meetingAppService;
    private readonly ICalendarSyncService _calendarSyncService;
    private readonly IConfirmationDispatchService _confirmationDispatchService;
    private readonly IReminderDispatchService _reminderDispatchService;
    private readonly IConversationFlowService _conversationFlowService;
    private readonly IAuditService _auditService;

    public MeetingsController(
        IMeetingAppService meetingAppService,
        ICalendarSyncService calendarSyncService,
        IConfirmationDispatchService confirmationDispatchService,
        IReminderDispatchService reminderDispatchService,
        IConversationFlowService conversationFlowService,
        IAuditService auditService)
    {
        _meetingAppService = meetingAppService;
        _calendarSyncService = calendarSyncService;
        _confirmationDispatchService = confirmationDispatchService;
        _reminderDispatchService = reminderDispatchService;
        _conversationFlowService = conversationFlowService;
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var meetings = await _meetingAppService.GetMeetingsAsync(CurrentUserId, IsAdministrator, cancellationToken);
        return View(meetings);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var meeting = await _meetingAppService.GetMeetingDetailAsync(id, CurrentUserId, IsAdministrator, cancellationToken);
        return View(meeting);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Administrator)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sync(CancellationToken cancellationToken)
    {
        var result = await _calendarSyncService.SyncTomorrowAsync(cancellationToken);

        await _auditService.RecordAsync(
            AuditActions.CalendarSync,
            $"Criadas: {result.Created}, Atualizadas: {result.Updated}, Ignoradas: {result.Skipped}, Agendas inacessíveis: {result.Failed}");

        TempData["SyncMessage"] =
            $"Sincronização concluída. Criadas: {result.Created}, Atualizadas: {result.Updated}, " +
            $"Ignoradas: {result.Skipped}, Agendas inacessíveis: {result.Failed}.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = Roles.Administrator)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RunRoutine(CancellationToken cancellationToken)
    {
        var syncResult = await _calendarSyncService.SyncTomorrowAsync(cancellationToken);
        var confirmations = await _confirmationDispatchService.DispatchForTomorrowAsync(cancellationToken);
        var reminders = await _reminderDispatchService.DispatchDueRemindersAsync(cancellationToken);

        await _auditService.RecordAsync(
            AuditActions.SchedulerRun,
            $"Sincronizadas: {syncResult.Created + syncResult.Updated}, Agendas inacessíveis: {syncResult.Failed}, " +
            $"Confirmações: {confirmations}, Lembretes: {reminders}");

        TempData["SyncMessage"] =
            $"Rotina executada. Reuniões sincronizadas: {syncResult.Created + syncResult.Updated}, " +
            $"agendas inacessíveis: {syncResult.Failed}, " +
            $"confirmações enviadas: {confirmations}, lembretes enviados: {reminders}.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = Roles.Administrator)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendConfirmation(int id, CancellationToken cancellationToken)
    {
        var result = await _confirmationDispatchService.DispatchForMeetingAsync(id, cancellationToken);

        await _auditService.RecordAsync(
            AuditActions.ConfirmationSentManually,
            $"Reunião {id}: {(result.IsSuccess ? "confirmação enviada" : $"falha ({result.Detail})")}");

        TempData["SyncMessage"] = result.IsSuccess
            ? "Confirmação enviada agora."
            : $"Não foi possível enviar a confirmação: {result.Detail}";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Roles = Roles.Administrator)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendReminder(int id, CancellationToken cancellationToken)
    {
        var result = await _reminderDispatchService.DispatchReminderForMeetingAsync(id, cancellationToken);

        await _auditService.RecordAsync(
            AuditActions.ReminderSentManually,
            $"Reunião {id}: {(result.IsSuccess ? "lembrete enviado" : $"falha ({result.Detail})")}");

        TempData["SyncMessage"] = result.IsSuccess
            ? "Lembrete enviado agora."
            : $"Não foi possível enviar o lembrete: {result.Detail}";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int id, string clientMessage, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(clientMessage))
        {
            TempData["SyncMessage"] = "Digite a mensagem do cliente para simular a resposta.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await _conversationFlowService.ProcessClientReplyAsync(id, clientMessage, cancellationToken);

        TempData["SyncMessage"] =
            $"Resposta processada. Intenção detectada: {DisplayLabels.ForIntent(result.Intent)}. " +
            $"Status atual: {DisplayLabels.ForStatus(result.Status)}.";

        return RedirectToAction(nameof(Details), new { id });
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private bool IsAdministrator => User.IsInRole(Roles.Administrator);
}
