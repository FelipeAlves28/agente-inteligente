namespace MeetingAgent.Application.Scheduling;

public sealed record ManualDispatchResult(bool IsSuccess, string Detail)
{
    public static ManualDispatchResult Success(string detail) => new(true, detail);

    public static ManualDispatchResult Failure(string detail) => new(false, detail);
}
