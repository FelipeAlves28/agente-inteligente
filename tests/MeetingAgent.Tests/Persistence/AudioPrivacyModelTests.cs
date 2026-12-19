using MeetingAgent.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MeetingAgent.Tests.Persistence;

/// <summary>
/// RNF20: o sistema não mantém o arquivo de áudio. O modelo persistido não pode ter nenhuma
/// coluna binária que permitisse guardar o conteúdo do áudio recebido.
/// </summary>
public sealed class AudioPrivacyModelTests
{
    [Fact]
    public void Model_WhenInspectingConversationEntities_ShouldNotHaveBinaryColumns()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        using var context = new AppDbContext(options);

        var binaryProperties = context.Model.GetEntityTypes()
            .Where(entity => entity.ClrType.Namespace?.StartsWith("MeetingAgent.Domain", StringComparison.Ordinal) == true)
            .SelectMany(entity => entity.GetProperties().Select(property => (Entity: entity.ClrType.Name, Property: property)))
            .Where(item => item.Property.ClrType == typeof(byte[]))
            .Select(item => $"{item.Entity}.{item.Property.Name}")
            .ToList();

        Assert.Empty(binaryProperties);
    }
}
