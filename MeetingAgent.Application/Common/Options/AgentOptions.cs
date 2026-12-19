namespace MeetingAgent.Application.Common.Options;

public sealed class AgentOptions
{
    public const string SectionName = "Agent";

    public string TimeZoneId { get; set; } = "America/Sao_Paulo";

    public int DefaultMeetingDurationMinutes { get; set; } = 60;

    public int BusinessHourStart { get; set; } = 9;

    public int BusinessHourEnd { get; set; } = 18;

    public int MorningSlotHour { get; set; } = 10;

    public int AfternoonSlotHour { get; set; } = 15;

    public int MaxConsecutiveReschedules { get; set; } = 3;

    public int SuggestedSlotsCount { get; set; } = 3;

    public int NoResponseTimeoutHours { get; set; } = 4;

    public int ReminderMinutesBefore { get; set; } = 30;

    public int AlternativeSearchStepMinutes { get; set; } = 30;

    public int SchedulerPollSeconds { get; set; } = 60;
}
