namespace MeetingAgent.Application.Users.Dtos;

public sealed record CreateUserRequest(
    string FullName,
    string Email,
    string Role,
    bool IsActive);
