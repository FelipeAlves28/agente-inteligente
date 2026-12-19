namespace MeetingAgent.Infrastructure.Calendar;

public sealed class GoogleCalendarOptions
{
    public const string SectionName = "GoogleCalendar";

    public string? ServiceAccountJsonPath { get; set; }

    public string ApplicationName { get; set; } = "MeetingAgent";

    public bool ImpersonateUsers { get; set; } = true;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ServiceAccountJsonPath);
}
