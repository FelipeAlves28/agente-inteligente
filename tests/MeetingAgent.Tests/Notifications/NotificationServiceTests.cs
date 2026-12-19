using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Identity;
using MeetingAgent.Domain.Notifications;
using MeetingAgent.Infrastructure.Identity;
using MeetingAgent.Infrastructure.Notifications;
using MeetingAgent.Infrastructure.Persistence;
using MeetingAgent.Application.Messaging;
using MeetingAgent.Tests.Messaging.Fakes;
using MeetingAgent.Tests.Users.Fakes;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace MeetingAgent.Tests.Notifications;

/// <summary>
/// RG-NOTIF.1: a notificação é persistida no painel (fonte da verdade) e o e-mail é em melhor esforço.
/// </summary>
public sealed class NotificationServiceTests : IDisposable
{
    private readonly IdentityTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact]
    public async Task NotifyImplanterAsync_WhenImplanterExists_ShouldPersistUnreadNotificationAndEmailIt()
    {
        var ana = await _host.AddUserAsync("ana@x.com", Roles.Implanter);
        var dispatcher = new FakeMessageDispatcher();

        await Notify(dispatcher, ana.Id, NotificationReason.ClientCancelled);

        var notification = Assert.Single(await ListNotificationsAsync());
        Assert.Equal(ana.Id, notification.ImplanterUserId);
        Assert.Equal(42, notification.MeetingId);
        Assert.False(notification.IsRead);
        Assert.Contains("cancelou", notification.Message);
        var email = Assert.Single(dispatcher.SentMessages);
        Assert.Equal(MessageChannel.Email, email.Channel);
        Assert.Equal("ana@x.com", email.Destination);
        Assert.Equal(notification.Message, email.Content);
    }

    [Fact]
    public async Task NotifyImplanterAsync_WhenEmailDeliveryFails_ShouldStillKeepPanelNotification()
    {
        var ana = await _host.AddUserAsync("ana@x.com", Roles.Implanter);
        var dispatcher = new FakeMessageDispatcher(MessageDeliveryResult.Failed("smtp indisponível"));

        await Notify(dispatcher, ana.Id, NotificationReason.ClientNoResponse);

        Assert.Single(await ListNotificationsAsync());
    }

    [Fact]
    public async Task NotifyImplanterAsync_WhenImplanterIsUnknown_ShouldPersistOnlyInPanel()
    {
        var dispatcher = new FakeMessageDispatcher();

        await Notify(dispatcher, "id-inexistente", NotificationReason.EscalatedToHuman);

        Assert.Single(await ListNotificationsAsync());
        Assert.Empty(dispatcher.SentMessages);
    }

    private async Task Notify(FakeMessageDispatcher dispatcher, string implanterUserId, NotificationReason reason)
    {
        using var scope = _host.Provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = new NotificationService(
            new NotificationRepository(context),
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
            dispatcher,
            NullLogger<NotificationService>.Instance);

        await service.NotifyImplanterAsync(42, implanterUserId, reason, "Detalhes.");
    }

    private async Task<List<Notification>> ListNotificationsAsync()
    {
        using var scope = _host.Provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Notifications.AsNoTracking().ToListAsync();
    }
}
