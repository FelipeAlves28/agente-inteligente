using MeetingAgent.Application.Conversations;

namespace MeetingAgent.Tests.Conversations;

public sealed class KeywordRescheduleRequestParserTests
{
    private readonly KeywordRescheduleRequestParser _parser = new();
    private static readonly DateTime NowLocal = new(2026, 8, 10, 12, 0, 0); // segunda-feira

    [Fact]
    public void Parse_Tomorrow_ShouldReturnDateAndTime()
    {
        var result = _parser.Parse("pode ser amanhã às 16h?", NowLocal);

        Assert.Equal(new DateOnly(2026, 8, 11), result.Date);
        Assert.Equal(new TimeOnly(16, 0), result.Time);
        Assert.True(result.HasExplicitDateTime);
    }

    [Fact]
    public void Parse_Today_WithColonTime_ShouldReturnDateAndTime()
    {
        var result = _parser.Parse("consigo hoje 14:30", NowLocal);

        Assert.Equal(new DateOnly(2026, 8, 10), result.Date);
        Assert.Equal(new TimeOnly(14, 30), result.Time);
    }

    [Fact]
    public void Parse_DayAfterTomorrow_ShouldAddTwoDays()
    {
        var result = _parser.Parse("depois de amanhã às 9h", NowLocal);

        Assert.Equal(new DateOnly(2026, 8, 12), result.Date);
        Assert.Equal(new TimeOnly(9, 0), result.Time);
    }

    [Fact]
    public void Parse_DayOfMonth_ShouldResolveInCurrentMonth()
    {
        var result = _parser.Parse("dia 11 às 16", NowLocal);

        Assert.Equal(new DateOnly(2026, 8, 11), result.Date);
        Assert.Equal(new TimeOnly(16, 0), result.Time);
    }

    [Fact]
    public void Parse_Weekday_ShouldResolveToNextOccurrence()
    {
        var result = _parser.Parse("pode ser sexta às 10h?", NowLocal);

        Assert.NotNull(result.Date);
        Assert.Equal(DayOfWeek.Friday, result.Date!.Value.DayOfWeek);
        Assert.True(result.Date > DateOnly.FromDateTime(NowLocal));
        Assert.Equal(new TimeOnly(10, 0), result.Time);
    }

    [Fact]
    public void Parse_AfternoonPeriod_ShouldAddTwelveHours()
    {
        var result = _parser.Parse("consigo amanhã às 3 da tarde", NowLocal);

        Assert.Equal(new TimeOnly(15, 0), result.Time);
    }

    [Fact]
    public void Parse_WithoutDateOrTime_ShouldReturnNone()
    {
        var result = _parser.Parse("preciso remarcar nossa reunião", NowLocal);

        Assert.Null(result.Date);
        Assert.Null(result.Time);
        Assert.False(result.HasExplicitDateTime);
    }

    [Fact]
    public void Parse_TimeOnly_ShouldReturnTimeWithoutDate()
    {
        // "pode mudar para 11:30?" traz só o horário; a data será a da própria reunião (Fluxo B).
        var result = _parser.Parse("pode mudar para 11:30?", NowLocal);

        Assert.Null(result.Date);
        Assert.Equal(new TimeOnly(11, 30), result.Time);
        Assert.True(result.HasTime);
        Assert.False(result.HasExplicitDateTime);
    }

    [Fact]
    public void ResolveLocalDateTime_WhenDateOmitted_ShouldUseFallbackDate()
    {
        var result = _parser.Parse("pode ser às 16h?", NowLocal);
        var fallback = new DateOnly(2026, 8, 20);

        var resolved = result.ResolveLocalDateTime(fallback);

        Assert.Equal(new DateTime(2026, 8, 20, 16, 0, 0), resolved);
    }

    [Fact]
    public void Parse_DayOfMonthOnly_ShouldNotInventTime()
    {
        var result = _parser.Parse("pode ser dia 20?", NowLocal);

        Assert.Equal(new DateOnly(2026, 8, 20), result.Date);
        Assert.Null(result.Time);
        Assert.False(result.HasExplicitDateTime);
    }
}
