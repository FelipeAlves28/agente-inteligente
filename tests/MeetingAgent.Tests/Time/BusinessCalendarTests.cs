using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Common.Time;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Time;

public sealed class BusinessCalendarTests
{
    private static readonly IBusinessCalendar Calendar = new BusinessCalendar(
        Options.Create(new AgentOptions { BusinessHourStart = 9, BusinessHourEnd = 18 }));

    // ---- IsBusinessDay ----

    [Theory]
    [InlineData(2026, 8, 3, true)]   // segunda
    [InlineData(2026, 8, 4, true)]   // terça
    [InlineData(2026, 8, 5, true)]   // quarta
    [InlineData(2026, 8, 6, true)]   // quinta
    [InlineData(2026, 8, 7, true)]   // sexta
    [InlineData(2026, 8, 8, false)]  // sábado
    [InlineData(2026, 8, 9, false)]  // domingo
    public void IsBusinessDay_ShouldReturnExpected(int year, int month, int day, bool expected)
        => Assert.Equal(expected, Calendar.IsBusinessDay(new DateOnly(year, month, day)));

    // ---- IsWithinBusinessHours ----

    [Fact]
    public void IsWithinBusinessHours_WhenStartAt9AndDuration60_ShouldReturnTrue()
        => Assert.True(Calendar.IsWithinBusinessHours(new DateTime(2026, 8, 5, 9, 0, 0), 60));

    [Fact]
    public void IsWithinBusinessHours_WhenStartAt17AndDuration60_ShouldReturnTrue()
        // 17:00 + 60min = 18:00 ≤ 18:00 → válido
        => Assert.True(Calendar.IsWithinBusinessHours(new DateTime(2026, 8, 5, 17, 0, 0), 60));

    [Fact]
    public void IsWithinBusinessHours_WhenStartBefore9_ShouldReturnFalse()
        => Assert.False(Calendar.IsWithinBusinessHours(new DateTime(2026, 8, 5, 8, 59, 0), 60));

    [Fact]
    public void IsWithinBusinessHours_WhenDurationExceedsEnd_ShouldReturnFalse_RF70()
        // RF70: 17:30 + 60min = 18:30 > 18:00 → inválido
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

    // ---- NextBusinessDay (RF72/RF73/RF74) ----

    [Theory]
    [InlineData(2026, 8, 3, 2026, 8, 4)]  // segunda → terça
    [InlineData(2026, 8, 4, 2026, 8, 5)]  // terça → quarta
    [InlineData(2026, 8, 5, 2026, 8, 6)]  // quarta → quinta
    [InlineData(2026, 8, 6, 2026, 8, 7)]  // quinta → sexta
    [InlineData(2026, 8, 7, 2026, 8, 10)] // sexta → segunda (RF73)
    [InlineData(2026, 8, 8, 2026, 8, 10)] // sábado → segunda
    [InlineData(2026, 8, 9, 2026, 8, 10)] // domingo → segunda
    public void NextBusinessDay_ShouldReturnExpected(int yr, int mo, int d, int eyr, int emo, int ed)
    {
        var result = Calendar.NextBusinessDay(new DateOnly(yr, mo, d));
        Assert.Equal(new DateOnly(eyr, emo, ed), result);
    }
}
