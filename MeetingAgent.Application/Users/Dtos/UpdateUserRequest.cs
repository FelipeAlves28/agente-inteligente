namespace MeetingAgent.Application.Users.Dtos;

public sealed record UpdateUserRequest(
    string UserId,
    string FullName,
    string Role,
    bool IsActive);
