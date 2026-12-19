using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Common.Time;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Time;

public sealed class BusinessCalendarTests
{
    private static readonly IBusinessCalendar Calendar = new BusinessCalendar(
        Options.Create(new AgentOptions { BusinessHourStart = 9, BusinessHourEnd = 18 }));

    [Theory]
    [InlineData(2026, 8, 3, true)]
    [InlineData(2026, 8, 4, true)]
    [InlineData(2026, 8, 5, true)]
    [InlineData(2026, 8, 6, true)]
    [InlineData(2026, 8, 7, true)]
    [InlineData(2026, 8, 8, false)]
    [InlineData(2026, 8, 9, false)]
    public void IsBusinessDay_ShouldReturnExpected(int year, int month, int day, bool expected)
        => Assert.Equal(expected, Calendar.IsBusinessDay(new DateOnly(year, month, day)));

    [Fact]
    public void IsWithinBusinessHours_WhenStartAt9AndDuration60_ShouldReturnTrue()
        => Assert.True(Calendar.IsWithinBusinessHours(new DateTime(2026, 8, 5, 9, 0, 0), 60));

    [Fact]
    public void IsWithinBusinessHours_WhenStartAt17AndDuration60_ShouldReturnTrue()
        => Assert.True(Calendar.IsWithinBusinessHours(new DateTime(2026, 8, 5, 17, 0, 0), 60));

    [Fact]
    public void IsWithinBusinessHours_WhenStartBefore9_ShouldReturnFalse()
        => Assert.False(Calendar.IsWithinBusinessHours(new DateTime(2026, 8, 5, 8, 59, 0), 60));

    [Fact]
    public void IsWithinBusinessHours_WhenDurationExceedsEnd_ShouldReturnFalse_RF70()
        => Assert.False(Calendar.IsWithinBusinessHours(new DateTime(2026, 8, 5, 17, 30, 0), 60));

    [Fact]
    public void IsWithinBusinessHours_WhenAfter18_ShouldReturnFalse()
        => Assert.False(Calendar.IsWithinBusinessHours(new DateTime(2026, 8, 5, 19, 0, 0), 60));

    [Fact]
    public void IsWithinBusinessHours_WhenSaturday_ShouldReturnFalse()
        => Assert.False(Calendar.IsWithinBusinessHours(new DateTime(2026, 8, 8, 10, 0, 0), 60));

    [Fact]
    public void IsWithinBusinessHours_WhenSunday_ShouldReturnFalse()
        => Assert.False(Calendar.IsWithinBusinessHours(new DateTime(2026, 8, 9, 10, 0, 0), 60));

    [Theory]
    [InlineData(2026, 8, 3, 2026, 8, 4)]
    [InlineData(2026, 8, 4, 2026, 8, 5)]
    [InlineData(2026, 8, 5, 2026, 8, 6)]
    [InlineData(2026, 8, 6, 2026, 8, 7)]
    [InlineData(2026, 8, 7, 2026, 8, 10)]
    [InlineData(2026, 8, 8, 2026, 8, 10)]
    [InlineData(2026, 8, 9, 2026, 8, 10)]
    public void NextBusinessDay_ShouldReturnExpected(int yr, int mo, int d, int eyr, int emo, int ed)
    {
        var result = Calendar.NextBusinessDay(new DateOnly(yr, mo, d));
        Assert.Equal(new DateOnly(eyr, emo, ed), result);
    }
}
