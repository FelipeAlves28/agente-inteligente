using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Infrastructure.Meetings;
using MeetingAgent.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MeetingAgent.Tests.Persistence;

public sealed class MeetingRepositoryTests
{
    private static readonly DateTime Scheduled = new(2026, 8, 3, 14, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task GetForUpdateAsync_WhenMeetingMutatedAndSaved_ShouldPersistChanges()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;

        var meetingId = await SeedScheduledMeetingAsync(options);

        await using (var context = new AppDbContext(options))
        {
            var repository = new MeetingRepository(context);

            var meeting = await repository.GetForUpdateAsync(meetingId);
            meeting!.Confirm();
            await repository.SaveChangesAsync();
        }

        await using (var context = new AppDbContext(options))
        {
            var persisted = await context.Meetings.AsNoTracking().SingleAsync(meeting => meeting.Id == meetingId);
            Assert.Equal(MeetingStatus.Confirmed, persisted.Status);
        }
    }

    [Fact]
    public async Task GetActiveByClientPhoneAsync_WhenPhoneDiffersOnlyInFormatting_ShouldMatchByDigits()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;

        var meetingId = await SeedScheduledMeetingAsync(options);

        await using var context = new AppDbContext(options);
        var repository = new MeetingRepository(context);

        var meeting = await repository.GetActiveByClientPhoneAsync("5511999990001");

        Assert.NotNull(meeting);
        Assert.Equal(meetingId, meeting!.Id);
    }

    [Fact]
    public async Task GetActiveByClientPhoneAsync_WhenIncomingNumberOmitsNinthDigit_ShouldMatchByLocalPart()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;

        var meetingId = await SeedScheduledMeetingAsync(options, "+5541991937037");

        await using var context = new AppDbContext(options);
        var repository = new MeetingRepository(context);

        // O WhatsApp/WAHA entrega o número sem o nono dígito (554191937037),
        // enquanto o cadastro tem o dígito (5541991937037).
        var meeting = await repository.GetActiveByClientPhoneAsync("554191937037");

        Assert.NotNull(meeting);
        Assert.Equal(meetingId, meeting!.Id);
    }

    private static async Task<int> SeedScheduledMeetingAsync(
        DbContextOptions<AppDbContext> options,
        string phoneNumber = "+5511999990001")
    {
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var meeting = new Meeting(
            "ana-id",
            "Ana",
            new Client("João", "XPTO", null, phoneNumber),
            "Implantação",
            Scheduled);

        context.Meetings.Add(meeting);
        await context.SaveChangesAsync();

        return meeting.Id;
    }
}
