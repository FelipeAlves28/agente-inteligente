using MeetingAgent.Application.Messaging;
using MeetingAgent.Application.Notifications;
using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Notifications;
using MeetingAgent.Domain.Repositories;
using MeetingAgent.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace MeetingAgent.Infrastructure.Notifications;

/// <summary>
/// Persiste a notificação no painel do implantador (fonte da verdade) e tenta,
/// em melhor esforço, enviar um e-mail de aviso.
/// </summary>
public sealed class NotificationService : INotificationService
{
    private const string EmailSubject = "MeetingAgent - Reunião requer atenção";

    private readonly INotificationRepository _notificationRepository;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMessageDispatcher _messageDispatcher;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        INotificationRepository notificationRepository,
        UserManager<ApplicationUser> userManager,
        IMessageDispatcher messageDispatcher,
        ILogger<NotificationService> logger)
    {
        _notificationRepository = notificationRepository;
        _userManager = userManager;
        _messageDispatcher = messageDispatcher;
        _logger = logger;
    }

    public async Task NotifyImplanterAsync(
        int meetingId,
        string implanterUserId,
        NotificationReason reason,
        string details,
        CancellationToken cancellationToken = default)
    {
        var message = BuildMessage(reason, meetingId, details);

        var notification = new Notification(implanterUserId, meetingId, reason, message);
        await _notificationRepository.AddAsync(notification, cancellationToken);
        await _notificationRepository.SaveChangesAsync(cancellationToken);

        await TrySendEmailAsync(implanterUserId, message, cancellationToken);
    }

    private async Task TrySendEmailAsync(string implanterUserId, string message, CancellationToken cancellationToken)
    {
        var implanter = await _userManager.FindByIdAsync(implanterUserId);
        if (implanter is null || string.IsNullOrWhiteSpace(implanter.Email))
        {
            _logger.LogWarning("Implantador {ImplanterUserId} sem e-mail; notificação apenas no painel.", implanterUserId);
            return;
        }

        var delivery = await _messageDispatcher.SendAsync(
            new OutboundMessage(MessageChannel.Email, implanter.Email, message, EmailSubject),
            cancellationToken);

        if (!delivery.IsDelivered)
            _logger.LogWarning("Falha ao enviar e-mail de notificação ao implantador {ImplanterUserId}: {Error}",
                implanterUserId, delivery.Error);
    }

    private static string BuildMessage(NotificationReason reason, int meetingId, string details)
        => reason switch
        {
            NotificationReason.ClientCancelled =>
                $"O cliente cancelou a reunião #{meetingId}. {details}",
            NotificationReason.ClientNoResponse =>
                $"A reunião #{meetingId} está sem resposta do cliente. {details}",
            NotificationReason.ConfirmationFailed =>
                $"A confirmação da reunião #{meetingId} não foi registrada no Google Calendar; a reunião permanece Agendada. {details}",
            _ =>
                $"A reunião #{meetingId} foi escalada para atendimento humano. {details}"
        };
}
