using System.Security.Claims;
using MeetingAgent.Application.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetingAgent.Web.Controllers;

[Authorize]
public sealed class NotificationsController : Controller
{
    private readonly INotificationAppService _notificationAppService;

    public NotificationsController(INotificationAppService notificationAppService)
    {
        _notificationAppService = notificationAppService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var notifications = await _notificationAppService.GetForUserAsync(CurrentUserId, cancellationToken);
        return View(notifications);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id, CancellationToken cancellationToken)
    {
        await _notificationAppService.MarkAsReadAsync(id, CurrentUserId, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
}
