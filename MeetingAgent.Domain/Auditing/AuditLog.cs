namespace MeetingAgent.Domain.Auditing;

public sealed class AuditLog
{
    public int Id { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public DateTime TimestampUtc { get; private set; }
    public string? UserId { get; private set; }
    public string? UserName { get; private set; }
    public string? Details { get; private set; }

    private AuditLog()
    {
    }

    public AuditLog(
        string action,
        DateTime timestampUtc,
        string? userId = null,
        string? userName = null,
        string? details = null)
    {
        if (string.IsNullOrWhiteSpace(action))
            throw new ArgumentException("A ação de auditoria é obrigatória.", nameof(action));

        Action = action;
        TimestampUtc = timestampUtc;
        UserId = userId;
        UserName = userName;
        Details = details;
    }
}
