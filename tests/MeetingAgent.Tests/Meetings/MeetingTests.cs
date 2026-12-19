using MeetingAgent.Domain.Clients;
using MeetingAgent.Domain.Common;
using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Tests.Meetings;

public sealed class MeetingTests
{
    private static readonly DateTime Start = new(2026, 8, 10, 14, 0, 0, DateTimeKind.Utc);

    private static Meeting NewMeeting(MeetingContext? context = null)
        => new(
            "ana-id",
            "Ana",
            new Client("João", "XPTO", "joao@xpto.com", null),
            "Implantação",
            Start,
            context: context);

    private static Meeting CancelledMeeting()
    {
        var meeting = NewMeeting();
        meeting.Cancel();
        return meeting;
    }

    [Fact]
    public void New_WhenCreated_ShouldStartScheduledWithoutReschedules()
    {
        var meeting = NewMeeting();

        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
        Assert.Equal(0, meeting.ConsecutiveRescheduleCount);
    }

    [Fact]
    public void MarkConfirmationSent_WhenScheduled_ShouldMoveToConfirmationSent()
    {
        var meeting = NewMeeting();

        meeting.MarkConfirmationSent();

        Assert.Equal(MeetingStatus.ConfirmationSent, meeting.Status);
    }

    [Fact]
    public void Confirm_WhenConfirmationSent_ShouldMoveToConfirmed()
    {
        var meeting = NewMeeting();
        meeting.MarkConfirmationSent();

        meeting.Confirm();

        Assert.Equal(MeetingStatus.Confirmed, meeting.Status);
    }

    [Fact]
    public void RequestReschedule_WhenSlotsProvided_ShouldStoreProposalsAndSetRescheduleRequested()
    {
        var meeting = NewMeeting();
        var slots = new[] { Start.AddDays(1), Start.AddDays(2) };

        meeting.RequestReschedule(slots);

        Assert.Equal(MeetingStatus.RescheduleRequested, meeting.Status);
        Assert.Equal(slots, meeting.ProposedRescheduleSlots);
    }

    [Fact]
    public void RequestReschedule_WhenListIsEmpty_ShouldThrowAndKeepState()
    {
        var meeting = NewMeeting();

        Assert.Throws<DomainException>(() => meeting.RequestReschedule(Array.Empty<DateTime>()));

        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
        Assert.Empty(meeting.ProposedRescheduleSlots);
    }

    [Fact]
    public void ConfirmReschedule_WhenProposalsExist_ShouldUpdateScheduleIncrementCounterAndClearProposals()
    {
        var meeting = NewMeeting();
        meeting.RequestReschedule(new[] { Start.AddDays(1) });
        var newStart = Start.AddDays(1);

        meeting.ConfirmReschedule(newStart);

        Assert.Equal(MeetingStatus.Rescheduled, meeting.Status);
        Assert.Equal(newStart, meeting.ScheduledAtUtc);
        Assert.Equal(1, meeting.ConsecutiveRescheduleCount);
        Assert.Empty(meeting.ProposedRescheduleSlots);
    }

    [Fact]
    public void ConfirmReschedule_WhenCalledRepeatedly_ShouldAccumulateCounterAcrossReschedules()
    {
        var meeting = NewMeeting();

        meeting.ConfirmReschedule(Start.AddDays(1));
        meeting.ConfirmReschedule(Start.AddDays(2));

        Assert.Equal(2, meeting.ConsecutiveRescheduleCount);
    }

    [Fact]
    public void ConfirmReschedule_WhenNewEndAndContextProvided_ShouldUpdateEndAndPreserveOtherContextFields()
    {
        var meeting = NewMeeting(new MeetingContext("Maria", "obs", "notas", Start.AddHours(1)));
        var newStart = Start.AddDays(1);
        var newEnd = newStart.AddHours(2);

        meeting.ConfirmReschedule(newStart, newEnd);

        Assert.Equal(newEnd, meeting.Context!.EndUtc);
        Assert.Equal("Maria", meeting.Context.RepresentativeName);
        Assert.Equal("obs", meeting.Context.Observations);
        Assert.Equal("notas", meeting.Context.AdditionalNotes);
    }

    [Fact]
    public void ConfirmReschedule_WhenNewEndIsOmitted_ShouldKeepExistingEnd()
    {
        var originalEnd = Start.AddHours(1);
        var meeting = NewMeeting(new MeetingContext("Maria", null, null, originalEnd));

        meeting.ConfirmReschedule(Start.AddDays(1));

        Assert.Equal(originalEnd, meeting.Context!.EndUtc);
    }

    [Fact]
    public void ConfirmReschedule_WhenNewEndButNoContext_ShouldNotCreateContext()
    {
        var meeting = NewMeeting();

        meeting.ConfirmReschedule(Start.AddDays(1), Start.AddDays(1).AddHours(1));

        Assert.Null(meeting.Context);
    }

    [Fact]
    public void MarkNoResponse_WhenConfirmationSent_ShouldMoveToNoResponse()
    {
        var meeting = NewMeeting();
        meeting.MarkConfirmationSent();

        meeting.MarkNoResponse();

        Assert.Equal(MeetingStatus.NoResponse, meeting.Status);
    }

    [Fact]
    public void Cancel_WhenScheduled_ShouldMoveToCancelled()
    {
        var meeting = NewMeeting();

        meeting.Cancel();

        Assert.Equal(MeetingStatus.Cancelled, meeting.Status);
    }

    [Fact]
    public void EscalateToHuman_WhenConfirmed_ShouldMoveToAwaitingHuman()
    {
        var meeting = NewMeeting();
        meeting.Confirm();

        meeting.EscalateToHuman();

        Assert.Equal(MeetingStatus.AwaitingHuman, meeting.Status);
    }

    [Theory]
    [InlineData(0, 2, true)]
    [InlineData(1, 2, true)]
    [InlineData(2, 2, false)]
    public void CanRescheduleAutomatically_WhenCounterVariesAgainstLimit_ShouldCompareCounterWithLimit(int reschedules, int limit, bool expected)
    {
        var meeting = NewMeeting();
        for (var i = 0; i < reschedules; i++)
            meeting.ConfirmReschedule(Start.AddDays(i + 1));

        Assert.Equal(expected, meeting.CanRescheduleAutomatically(limit));
    }

    public static TheoryData<string, Action<Meeting>> MutationsOnCancelledMeeting => new()
    {
        { nameof(Meeting.Confirm), m => m.Confirm() },
        { nameof(Meeting.MarkConfirmationSent), m => m.MarkConfirmationSent() },
        { nameof(Meeting.RequestReschedule), m => m.RequestReschedule(new[] { Start.AddDays(1) }) },
        { nameof(Meeting.ConfirmReschedule), m => m.ConfirmReschedule(Start.AddDays(1)) },
        { nameof(Meeting.MarkNoResponse), m => m.MarkNoResponse() },
        { nameof(Meeting.Cancel), m => m.Cancel() },
        { nameof(Meeting.EscalateToHuman), m => m.EscalateToHuman() },
    };

    [Theory]
    [MemberData(nameof(MutationsOnCancelledMeeting))]
    public void CancelledMeeting_WhenMutated_ShouldRejectMutationAndStayCancelled(string operation, Action<Meeting> mutate)
    {
        var meeting = CancelledMeeting();

        Assert.Throws<DomainException>(() => mutate(meeting));

        Assert.True(meeting.Status == MeetingStatus.Cancelled, $"{operation} alterou a reunião cancelada.");
    }
}
