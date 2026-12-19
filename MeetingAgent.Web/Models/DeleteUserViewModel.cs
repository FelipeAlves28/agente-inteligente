namespace MeetingAgent.Web.Models;

public sealed class DeleteUserViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsSelf { get; set; }
}
