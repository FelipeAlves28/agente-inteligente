namespace MeetingAgent.Application.Conversations;

public sealed record RescheduleRequest(DateOnly? Date, TimeOnly? Time)
{
    public static readonly RescheduleRequest None = new(null, null);

    public bool HasExplicitDateTime => Date is not null && Time is not null;

    public bool HasTime => Time is not null;

    public DateTime? ResolveLocalDateTime(DateOnly fallbackDate)
        => Time is null
            ? null
            : (Date ?? fallbackDate).ToDateTime(Time.Value, DateTimeKind.Unspecified);
}
