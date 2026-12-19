using MeetingAgent.Application.Notifications;
using MeetingAgent.Domain.Common;
using MeetingAgent.Domain.Notifications;
using MeetingAgent.Infrastructure.Notifications;
using MeetingAgent.Infrastructure.Persistence;
using MeetingAgent.Tests.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MeetingAgent.Tests.Notifications;

/// <summary>
/// RG-NOTIF.2: cada implantador vê e gerencia apenas as próprias notificações.
/// Usa o repositório real sobre SQLite para validar o filtro por dono na consulta.
/// </summary>
public sealed class NotificationAppServiceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly DbContextOptions<AppDbContext> _options;

    public NotificationAppServiceTests()
    {
        _connection.Open();
        _options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;

        using var context = new AppDbContext(_options);
        context.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public async Task GetForUserAsync_WhenOtherImplantersHaveNotifications_ShouldReturnOnlyOwn()
    {
        var ownId = await SeedAsync("ana-id", 10, NotificationReason.ClientCancelled, "Cliente cancelou");
        await SeedAsync("bia-id", 11, NotificationReason.EscalatedToHuman, "Escalada");

        var items = await WithService(service => service.GetForUserAsync("ana-id"));

        var item = Assert.Single(items);
        Assert.Equal(ownId, item.Id);
        Assert.Equal(10, item.MeetingId);
        Assert.Equal(NotificationReason.ClientCancelled, item.Reason);
        Assert.False(item.IsRead);
    }

    [Fact]
    public async Task GetForUserAsync_WhenUserHasNoNotifications_ShouldReturnEmpty()
    {
        await SeedAsync("bia-id", 11, NotificationReason.EscalatedToHuman, "Escalada");

        var items = await WithService(service => service.GetForUserAsync("ana-id"));

        Assert.Empty(items);
    }

    [Fact]
    public async Task GetUnreadCountAsync_WhenUserHasOtherNotifications_ShouldCountOnlyOwnUnread()
    {
        var read = await SeedAsync("ana-id", 10, NotificationReason.ClientCancelled, "Lida");
        await SeedAsync("ana-id", 12, NotificationReason.ClientNoResponse, "Não lida");
        await SeedAsync("bia-id", 11, NotificationReason.EscalatedToHuman, "De outra pessoa");
        await WithService(service => service.MarkAsReadAsync(read, "ana-id"));

        var unread = await WithService(service => service.GetUnreadCountAsync("ana-id"));

        Assert.Equal(1, unread);
    }

    [Fact]
    public async Task MarkAsReadAsync_WhenOwner_ShouldPersistReadState()
    {
        var id = await SeedAsync("ana-id", 10, NotificationReason.ClientCancelled, "Cliente cancelou");

        await WithService(service => service.MarkAsReadAsync(id, "ana-id"));

        await using var context = new AppDbContext(_options);
        var persisted = await context.Notifications.AsNoTracking().SingleAsync(notification => notification.Id == id);
        Assert.True(persisted.IsRead);
        Assert.NotNull(persisted.ReadAtUtc);
    }

    [Fact]
    public async Task MarkAsReadAsync_WhenAlreadyRead_ShouldKeepReadState()
    {
        var id = await SeedAsync("ana-id", 10, NotificationReason.ClientCancelled, "Cliente cancelou");
        await WithService(service => service.MarkAsReadAsync(id, "ana-id"));

        await WithService(service => service.MarkAsReadAsync(id, "ana-id"));

        Assert.Equal(0, await WithService(service => service.GetUnreadCountAsync("ana-id")));
    }

    [Fact]
    public async Task MarkAsReadAsync_WhenNotificationBelongsToAnotherUser_ShouldThrowNotFoundAndKeepUnread()
    {
        var id = await SeedAsync("ana-id", 10, NotificationReason.ClientCancelled, "Cliente cancelou");

        await Assert.ThrowsAsync<NotFoundException>(() => WithService(service => service.MarkAsReadAsync(id, "bia-id")));

        await using var context = new AppDbContext(_options);
        var persisted = await context.Notifications.AsNoTracking().SingleAsync(notification => notification.Id == id);
        Assert.False(persisted.IsRead);
        Assert.Null(persisted.ReadAtUtc);
    }

    [Fact]
    public async Task MarkAsReadAsync_WhenNotificationDoesNotExist_ShouldThrowNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => WithService(service => service.MarkAsReadAsync(999, "ana-id")));
    }

    private async Task<int> SeedAsync(string implanterUserId, int meetingId, NotificationReason reason, string message)
    {
        await using var context = new AppDbContext(_options);
        var notification = new Notification(implanterUserId, meetingId, reason, message);
        context.Notifications.Add(notification);
        await context.SaveChangesAsync();
        return notification.Id;
    }

    private async Task<T> WithService<T>(Func<NotificationAppService, Task<T>> action)
    {
        await using var context = new AppDbContext(_options);
        var service = new NotificationAppService(
            new NotificationRepository(context),
            new FakeClock(new DateTime(2026, 8, 5, 12, 0, 0, DateTimeKind.Utc)));

        return await action(service);
    }

    private Task WithService(Func<NotificationAppService, Task> action)
        => WithService<int>(async service =>
        {
            await action(service);
            return 0;
        });
}
