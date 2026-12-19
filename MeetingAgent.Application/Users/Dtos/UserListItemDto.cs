namespace MeetingAgent.Application.Users.Dtos;

public sealed record UserListItemDto(
    string Id,
    string FullName,
    string Email,
    string Role,
    bool IsActive);
