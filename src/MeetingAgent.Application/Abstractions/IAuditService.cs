namespace MeetingAgent.Application.Abstractions;

public interface IAuditService
{
    Task RecordAsync(string action, string? details = null, CancellationToken cancellationToken = default);
}
