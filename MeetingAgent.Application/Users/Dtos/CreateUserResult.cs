namespace MeetingAgent.Application.Users.Dtos;

public sealed record CreateUserResult(bool Success, string? Error, string? TemporaryPassword)
{
    public static CreateUserResult Ok(string temporaryPassword) => new(true, null, temporaryPassword);

    public static CreateUserResult Fail(string error) => new(false, error, null);
}
