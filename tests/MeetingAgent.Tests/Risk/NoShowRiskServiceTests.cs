using MeetingAgent.Application.Risk;
using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Tests.Common;

namespace MeetingAgent.Tests.Risk;

public sealed class NoShowRiskServiceTests
{
    private static readonly DateTime Now = new(2026, 8, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FarFuture = new(2026, 8, 20, 14, 0, 0, DateTimeKind.Utc);

    private readonly NoShowRiskService _service = new(new FakeClock(Now));

    [Fact]
    public void Assess_WhenMeetingConfirmed_ShouldReturnLowRisk()
    {
        var meeting = MeetingWith(m => m.Confirm());

        var assessment = _service.Assess(meeting);

        Assert.Equal(NoShowRiskLevel.Low, assessment.Level);
    }

    [Fact]
    public void Assess_WhenClientHasNotResponded_ShouldReturnHighRisk()
    {
        var meeting = MeetingWith(m => m.MarkNoResponse());

        var assessment = _service.Assess(meeting);

        Assert.Equal(NoShowRiskLevel.High, assessment.Level);
        Assert.NotEmpty(assessment.Reasons);
    }

    [Fact]
    public void Assess_WhenEscalatedToHuman_ShouldReturnHighOrMediumRisk()
    {
        var meeting = MeetingWith(m => m.EscalateToHuman());

        var assessment = _service.Assess(meeting);

        Assert.True(assessment.Score >= 40);
    }

    [Fact]
    public void Assess_WhenScheduledFarAndHasPhone_ShouldReturnLowRisk()
    {
        var meeting = MeetingWith(_ => { });

        var assessment = _service.Assess(meeting);

        Assert.Equal(NoShowRiskLevel.Low, assessment.Level);
    }

    [Fact]
    public void Assess_WhenRescheduledMultipleTimes_ShouldIncreaseRisk()
    {
        var meeting = MeetingWith(m =>
        {
            m.RequestReschedule(new[] { FarFuture.AddDays(1) });
            m.ConfirmReschedule(FarFuture.AddDays(1));
            m.RequestReschedule(new[] { FarFuture.AddDays(2) });
            m.ConfirmReschedule(FarFuture.AddDays(2));
        });

        var assessment = _service.Assess(meeting);

        Assert.Equal(NoShowRiskLevel.High, assessment.Level);
    }

    [Fact]
    public void Assess_WhenUnconfirmedAndMeetingIsSoon_ShouldRaiseRiskForProximity()
    {
        var soon = Now.AddHours(6);
        var meeting = new Meeting("ana-id", "Ana", new Client("João", "XPTO", null, "+5511999990001"), "Implantação", soon);
        meeting.MarkConfirmationSent();

        var assessment = _service.Assess(meeting);

        Assert.Equal(NoShowRiskLevel.Medium, assessment.Level);
        Assert.Contains(assessment.Reasons, reason => reason.Contains("24h"));
    }

    private static Meeting MeetingWith(Action<Meeting> arrange)
    {
        var meeting = new Meeting(
            "ana-id",
            "Ana",
            new Client("João", "XPTO", null, "+5511999990001"),
            "Implantação",
            FarFuture);

        arrange(meeting);
        return meeting;
    }
}
