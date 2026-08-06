using MeetingAgent.Application.Common.Options;
using MeetingAgent.Infrastructure.Time;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Tests.Time;

public sealed class SystemClockTests
{
    private static SystemClock Create(string timeZoneId)
        => new(Options.Create(new AgentOptions { TimeZoneId = timeZoneId }), NullLogger<SystemClock>.Instance);

    [Fact]
    public void ToLocal_ShouldConvertUtcToConfiguredTimeZone_RF40()
    {
        var clock = Create("America/Sao_Paulo"); // UTC-3, sem horário de verão

        var local = clock.ToLocal(new DateTime(2026, 8, 10, 17, 0, 0, DateTimeKind.Utc));

        Assert.Equal(new DateTime(2026, 8, 10, 14, 0, 0), local); // 17:00 UTC => 14:00 local
    }

    [Fact]
    public void ToUtc_ShouldConvertLocalToUtc_RF40()
    {
        var clock = Create("America/Sao_Paulo");

        var utc = clock.ToUtc(new DateTime(2026, 8, 10, 14, 0, 0));

        Assert.Equal(new DateTime(2026, 8, 10, 17, 0, 0, DateTimeKind.Utc), utc);
    }

    [Fact]
    public void Constructor_WhenTimeZoneIsInvalid_ShouldFallBackToUtc_RNF07()
    {
        var clock = Create("Fuso/Inexistente");

        Assert.Equal(TimeZoneInfo.Utc, clock.TimeZone);
        var value = new DateTime(2026, 8, 10, 17, 0, 0, DateTimeKind.Utc);
        Assert.Equal(value, clock.ToLocal(value));
    }
}
