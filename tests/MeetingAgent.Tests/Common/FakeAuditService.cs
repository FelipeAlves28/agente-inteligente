using MeetingAgent.Application.Abstractions;

namespace MeetingAgent.Tests.Common;

public sealed class FakeAuditService : IAuditService
{
    public List<(string Action, string? Details)> Records { get; } = new();

    public Task RecordAsync(string action, string? details = null, CancellationToken cancellationToken = default)
    {
        Records.Add((action, details));
        return Task.CompletedTask;
    }
}
