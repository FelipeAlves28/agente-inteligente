namespace MeetingAgent.Application.Users.Dtos;

public sealed record DeleteUserResult(bool Success, string? Error, bool IsSelfDeletion)
{
    public static DeleteUserResult Ok(bool isSelfDeletion) => new(true, null, isSelfDeletion);

    public static DeleteUserResult Fail(string error, bool isSelfDeletion) => new(false, error, isSelfDeletion);
}
