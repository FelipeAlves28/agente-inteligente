using MeetingAgent.Application.Conversations;

namespace MeetingAgent.Tests.Conversations;

public sealed class RescheduleChoiceInterpreterTests
{
    private static readonly IReadOnlyList<DateTime> Slots = new[]
    {
        new DateTime(2026, 8, 5, 9, 0, 0, DateTimeKind.Utc),
        new DateTime(2026, 8, 6, 9, 0, 0, DateTimeKind.Utc),
        new DateTime(2026, 8, 7, 9, 0, 0, DateTimeKind.Utc)
    };

    private readonly RescheduleChoiceInterpreter _interpreter = new();

    [Theory]
    [InlineData("Pode ser a opção 2", 1)]
    [InlineData("Prefiro o segundo horário", 1)]
    [InlineData("O primeiro está ótimo", 0)]
    [InlineData("Vou de 3", 2)]
    public void Interpret_WhenChoiceIdentified_ShouldReturnMatchingSlot(string message, int expectedIndex)
    {
        var chosen = _interpreter.Interpret(message, Slots);

        Assert.Equal(Slots[expectedIndex], chosen);
    }

    [Fact]
    public void Interpret_WhenMessageMentionsDayOfMonth_ShouldReturnSlotForThatDay()
    {
        var chosen = _interpreter.Interpret("Pode ser dia 06", Slots);

        Assert.Equal(Slots[1], chosen);
    }

    [Fact]
    public void Interpret_WhenChoiceNotIdentified_ShouldReturnNull()
    {
        var chosen = _interpreter.Interpret("Não sei, qualquer um serve", Slots);

        Assert.Null(chosen);
    }

    [Fact]
    public void Interpret_WhenNoSlotsProposed_ShouldReturnNull()
    {
        var chosen = _interpreter.Interpret("opção 1", Array.Empty<DateTime>());

        Assert.Null(chosen);
    }
}
